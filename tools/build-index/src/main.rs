use serde_json::{json, Map, Value};
use std::collections::{BTreeMap, HashSet};
use std::env;
use std::fs;
use std::path::{Path, PathBuf};
use std::process::ExitCode;
use std::time::{SystemTime, UNIX_EPOCH};

const DEFAULT_REPO_URL: &str = "https://github.com/vibeunion/codex-native-marketplace";

#[derive(Debug)]
enum FrontmatterValue {
    Scalar(String),
    List(Vec<String>),
}

fn strip_outer_quotes(input: &str) -> &str {
    let s = input.trim();
    if s.len() >= 2
        && ((s.starts_with('"') && s.ends_with('"'))
            || (s.starts_with('\'') && s.ends_with('\'')))
    {
        &s[1..s.len() - 1]
    } else {
        s
    }
}

fn parse_frontmatter(text: &str) -> Result<BTreeMap<String, FrontmatterValue>, String> {
    let lines: Vec<&str> = text.lines().collect();
    if lines.is_empty() || lines[0].trim() != "---" {
        return Err("Missing starting '---' YAML frontmatter delimiter".into());
    }

    let Some(end_idx) = lines.iter().skip(1).position(|l| l.trim() == "---").map(|i| i + 1) else {
        return Err("Missing closing '---' YAML frontmatter delimiter".into());
    };

    let mut data: BTreeMap<String, FrontmatterValue> = BTreeMap::new();
    let mut current_list_key: Option<String> = None;

    for raw in &lines[1..end_idx] {
        let stripped = raw.trim();
        if stripped.is_empty() || stripped.starts_with('#') {
            continue;
        }
        if let Some(rest) = stripped.strip_prefix("- ") {
            if let Some(ref key) = current_list_key {
                let item = strip_outer_quotes(rest).to_string();
                match data.get_mut(key) {
                    Some(FrontmatterValue::List(list)) => list.push(item),
                    _ => {
                        data.insert(key.clone(), FrontmatterValue::List(vec![item]));
                    }
                }
                continue;
            }
        }
        current_list_key = None;
        let Some((k, v)) = raw.split_once(':') else {
            continue;
        };
        let key = k.trim().to_string();
        let val = v.trim();
        if val.is_empty() {
            data.insert(key.clone(), FrontmatterValue::List(Vec::new()));
            current_list_key = Some(key);
        } else if val.starts_with('[') && val.ends_with(']') {
            let inner = val[1..val.len() - 1].trim();
            let list = if inner.is_empty() {
                Vec::new()
            } else {
                inner
                    .split(',')
                    .map(|part| strip_outer_quotes(part).to_string())
                    .filter(|s| !s.is_empty())
                    .collect()
            };
            data.insert(key, FrontmatterValue::List(list));
        } else {
            data.insert(
                key,
                FrontmatterValue::Scalar(strip_outer_quotes(val).to_string()),
            );
        }
    }

    Ok(data)
}

fn fm_str(map: &BTreeMap<String, FrontmatterValue>, key: &str) -> String {
    match map.get(key) {
        Some(FrontmatterValue::Scalar(s)) => s.clone(),
        _ => String::new(),
    }
}

fn fm_opt(map: &BTreeMap<String, FrontmatterValue>, key: &str) -> Option<String> {
    let s = fm_str(map, key);
    if s.trim().is_empty() {
        None
    } else {
        Some(s)
    }
}

fn fm_tags(map: &BTreeMap<String, FrontmatterValue>, key: &str) -> Vec<String> {
    match map.get(key) {
        Some(FrontmatterValue::List(list)) => {
            list.iter().map(|s| s.trim().to_string()).filter(|s| !s.is_empty()).collect()
        }
        Some(FrontmatterValue::Scalar(s)) => s
            .split(',')
            .map(|part| part.trim().to_string())
            .filter(|p| !p.is_empty())
            .collect(),
        None => Vec::new(),
    }
}

fn json_str(map: &Map<String, Value>, key: &str) -> String {
    map.get(key)
        .and_then(|v| v.as_str())
        .unwrap_or_default()
        .to_string()
}

fn json_opt(map: &Map<String, Value>, key: &str) -> Option<String> {
    let s = json_str(map, key);
    if s.trim().is_empty() {
        None
    } else {
        Some(s)
    }
}

fn json_tags(map: &Map<String, Value>, key: &str) -> Vec<String> {
    match map.get(key) {
        Some(Value::Array(arr)) => arr
            .iter()
            .filter_map(|v| v.as_str())
            .map(|s| s.trim().to_string())
            .filter(|s| !s.is_empty())
            .collect(),
        Some(Value::String(s)) => s
            .split(',')
            .map(|part| part.trim().to_string())
            .filter(|p| !p.is_empty())
            .collect(),
        _ => Vec::new(),
    }
}

fn validate_id(source: &Path, id: &str) -> Result<(), String> {
    if id.is_empty()
        || !id
            .chars()
            .all(|c| c.is_ascii_lowercase() || c.is_ascii_digit() || c == '-')
    {
        return Err(format!(
            "{}: id '{}' must match ^[a-z0-9-]+$",
            source.display(),
            id
        ));
    }
    Ok(())
}

fn require_non_empty<'a>(
    source: &Path,
    pairs: &[(&'a str, &'a str)],
) -> Result<(), String> {
    let missing: Vec<&str> = pairs
        .iter()
        .filter(|(_, val)| val.trim().is_empty())
        .map(|(k, _)| *k)
        .collect();
    if !missing.is_empty() {
        return Err(format!(
            "{}: missing required non-empty fields: {}",
            source.display(),
            missing.join(", ")
        ));
    }
    Ok(())
}

fn to_posix_relative(root: &Path, target: &Path) -> Result<String, String> {
    let rel = target
        .strip_prefix(root)
        .map_err(|e| format!("Failed to relativize {}: {e}", target.display()))?;
    let parts: Vec<String> = rel
        .components()
        .map(|c| c.as_os_str().to_string_lossy().into_owned())
        .collect();
    Ok(parts.join("/"))
}

fn sorted_entries(dir: &Path) -> Result<Vec<PathBuf>, String> {
    let mut entries = Vec::new();
    for entry in fs::read_dir(dir).map_err(|e| format!("Failed to read {}: {e}", dir.display()))? {
        let entry = entry.map_err(|e| format!("Dir entry error in {}: {e}", dir.display()))?;
        entries.push(entry.path());
    }
    entries.sort();
    Ok(entries)
}

fn collect_skills(root: &Path) -> Result<Vec<Value>, String> {
    let mut items = Vec::new();
    let skills_dir = root.join("skills");
    if !skills_dir.exists() {
        return Ok(items);
    }
    for skill_dir in sorted_entries(&skills_dir)? {
        if !skill_dir.is_dir() {
            continue;
        }
        let skill_md = skill_dir.join("SKILL.md");
        if !skill_md.exists() {
            return Err(format!("{}: missing SKILL.md", skill_dir.display()));
        }
        let raw = fs::read_to_string(&skill_md)
            .map_err(|e| format!("Failed to read {}: {e}", skill_md.display()))?;
        let fm = parse_frontmatter(&raw)?;
        let item_id = skill_dir
            .file_name()
            .and_then(|n| n.to_str())
            .ok_or_else(|| format!("Invalid UTF-8 dir name: {}", skill_dir.display()))?;
        validate_id(&skill_md, item_id)?;

        let name_zh = fm_str(&fm, "name_zh");
        let name_en = fm_str(&fm, "name_en");
        let desc_zh = fm_str(&fm, "description_zh");
        let desc_en = fm_str(&fm, "description_en");
        let cat_zh = fm_str(&fm, "category_zh");
        let cat_en = fm_str(&fm, "category_en");
        require_non_empty(
            &skill_md,
            &[
                ("name_zh", &name_zh),
                ("name_en", &name_en),
                ("description_zh", &desc_zh),
                ("description_en", &desc_en),
                ("category_zh", &cat_zh),
                ("category_en", &cat_en),
            ],
        )?;

        items.push(json!({
            "id": item_id,
            "kind": "skill",
            "name": fm_opt(&fm, "name").unwrap_or_else(|| name_en.clone()),
            "name_zh": name_zh,
            "name_en": name_en,
            "description": fm_opt(&fm, "description").unwrap_or_else(|| desc_en.clone()),
            "description_zh": desc_zh,
            "description_en": desc_en,
            "category": fm_opt(&fm, "category").unwrap_or_else(|| cat_en.clone()),
            "category_zh": cat_zh,
            "category_en": cat_en,
            "version": fm_opt(&fm, "version").unwrap_or_else(|| "1.0.0".into()),
            "author": fm_opt(&fm, "author").unwrap_or_else(|| "codex-native".into()),
            "path": to_posix_relative(root, &skill_md)?,
            "repository": fm_opt(&fm, "repository"),
            "tags": fm_tags(&fm, "tags"),
            "mcp": Value::Null,
        }));
    }
    Ok(items)
}

fn collect_mcp(root: &Path) -> Result<Vec<Value>, String> {
    let mut items = Vec::new();
    let mcp_dir = root.join("mcp");
    if !mcp_dir.exists() {
        return Ok(items);
    }
    for json_path in sorted_entries(&mcp_dir)? {
        if json_path.extension().and_then(|e| e.to_str()) != Some("json") {
            continue;
        }
        let raw_text = fs::read_to_string(&json_path)
            .map_err(|e| format!("Failed to read {}: {e}", json_path.display()))?;
        let raw: Map<String, Value> = serde_json::from_str(&raw_text)
            .map_err(|e| format!("Invalid JSON in {}: {e}", json_path.display()))?;
        let stem = json_path
            .file_stem()
            .and_then(|s| s.to_str())
            .ok_or_else(|| format!("Invalid filename: {}", json_path.display()))?;
        let item_id = json_opt(&raw, "id").unwrap_or_else(|| stem.to_string());
        validate_id(&json_path, &item_id)?;

        let name_zh = json_str(&raw, "name_zh");
        let name_en = json_str(&raw, "name_en");
        let desc_zh = json_str(&raw, "description_zh");
        let desc_en = json_str(&raw, "description_en");
        let cat_zh = json_str(&raw, "category_zh");
        let cat_en = json_str(&raw, "category_en");
        require_non_empty(
            &json_path,
            &[
                ("name_zh", &name_zh),
                ("name_en", &name_en),
                ("description_zh", &desc_zh),
                ("description_en", &desc_en),
                ("category_zh", &cat_zh),
                ("category_en", &cat_en),
            ],
        )?;

        let mcp_spec = raw
            .get("mcp")
            .and_then(|v| v.as_object())
            .ok_or_else(|| format!("{}: missing 'mcp' object", json_path.display()))?;
        let cmd = json_opt(mcp_spec, "command");
        let url = json_opt(mcp_spec, "url");
        if cmd.is_none() && url.is_none() {
            return Err(format!(
                "{}: 'mcp' object must define 'command' or 'url'",
                json_path.display()
            ));
        }

        let args: Vec<String> = mcp_spec
            .get("args")
            .and_then(|v| v.as_array())
            .map(|arr| {
                arr.iter()
                    .filter_map(|v| v.as_str().map(str::to_string))
                    .collect()
            })
            .unwrap_or_default();
        let env_hints: Vec<String> = mcp_spec
            .get("env_hints")
            .and_then(|v| v.as_array())
            .map(|arr| {
                arr.iter()
                    .filter_map(|v| v.as_str().map(str::to_string))
                    .collect()
            })
            .unwrap_or_default();

        items.push(json!({
            "id": item_id,
            "kind": "mcp",
            "name": json_opt(&raw, "name").unwrap_or_else(|| name_en.clone()),
            "name_zh": name_zh,
            "name_en": name_en,
            "description": json_opt(&raw, "description").unwrap_or_else(|| desc_en.clone()),
            "description_zh": desc_zh,
            "description_en": desc_en,
            "category": json_opt(&raw, "category").unwrap_or_else(|| cat_en.clone()),
            "category_zh": cat_zh,
            "category_en": cat_en,
            "version": json_opt(&raw, "version").unwrap_or_else(|| "1.0.0".into()),
            "author": json_opt(&raw, "author").unwrap_or_else(|| "codex-native".into()),
            "path": to_posix_relative(root, &json_path)?,
            "repository": json_opt(&raw, "repository"),
            "tags": json_tags(&raw, "tags"),
            "mcp": {
                "command": cmd.unwrap_or_default(),
                "args": args,
                "url": url,
                "transport": json_opt(mcp_spec, "transport"),
                "env_hints": env_hints,
            },
        }));
    }
    Ok(items)
}

fn collect_markdown_profiles(root: &Path, subdir: &str, kind: &str) -> Result<Vec<Value>, String> {
    let mut items = Vec::new();
    let dir = root.join(subdir);
    if !dir.exists() {
        return Ok(items);
    }
    for md_path in sorted_entries(&dir)? {
        if md_path.extension().and_then(|e| e.to_str()) != Some("md") {
            continue;
        }
        let raw = fs::read_to_string(&md_path)
            .map_err(|e| format!("Failed to read {}: {e}", md_path.display()))?;
        let fm = parse_frontmatter(&raw)?;
        let item_id = md_path
            .file_stem()
            .and_then(|s| s.to_str())
            .ok_or_else(|| format!("Invalid filename: {}", md_path.display()))?;
        validate_id(&md_path, item_id)?;

        let name_zh = fm_str(&fm, "name_zh");
        let name_en = fm_str(&fm, "name_en");
        let desc_zh = fm_str(&fm, "description_zh");
        let desc_en = fm_str(&fm, "description_en");
        let cat_zh = fm_str(&fm, "category_zh");
        let cat_en = fm_str(&fm, "category_en");
        require_non_empty(
            &md_path,
            &[
                ("name_zh", &name_zh),
                ("name_en", &name_en),
                ("description_zh", &desc_zh),
                ("description_en", &desc_en),
                ("category_zh", &cat_zh),
                ("category_en", &cat_en),
            ],
        )?;

        items.push(json!({
            "id": item_id,
            "kind": kind,
            "name": fm_opt(&fm, "name").unwrap_or_else(|| name_en.clone()),
            "name_zh": name_zh,
            "name_en": name_en,
            "description": fm_opt(&fm, "description").unwrap_or_else(|| desc_en.clone()),
            "description_zh": desc_zh,
            "description_en": desc_en,
            "category": fm_opt(&fm, "category").unwrap_or_else(|| cat_en.clone()),
            "category_zh": cat_zh,
            "category_en": cat_en,
            "version": fm_opt(&fm, "version").unwrap_or_else(|| "1.0.0".into()),
            "author": fm_opt(&fm, "author").unwrap_or_else(|| "codex-native".into()),
            "path": to_posix_relative(root, &md_path)?,
            "repository": fm_opt(&fm, "repository"),
            "tags": fm_tags(&fm, "tags"),
            "mcp": Value::Null,
        }));
    }
    Ok(items)
}

fn collect_plugins(root: &Path) -> Result<Vec<Value>, String> {
    let mut items = Vec::new();
    let plugins_dir = root.join("plugins");
    if !plugins_dir.exists() {
        return Ok(items);
    }
    for plugin_dir in sorted_entries(&plugins_dir)? {
        if !plugin_dir.is_dir() {
            continue;
        }
        let manifest_path = plugin_dir.join(".codex-plugin").join("plugin.json");
        if !manifest_path.exists() {
            return Err(format!(
                "{}: missing .codex-plugin/plugin.json",
                plugin_dir.display()
            ));
        }
        let manifest_raw = fs::read_to_string(&manifest_path)
            .map_err(|e| format!("Failed to read {}: {e}", manifest_path.display()))?;
        let manifest: Map<String, Value> = serde_json::from_str(&manifest_raw)
            .map_err(|e| format!("Invalid JSON in {}: {e}", manifest_path.display()))?;

        let meta_path = plugin_dir.join("marketplace_meta.json");
        let (source_path, meta): (&Path, Map<String, Value>) = if meta_path.exists() {
            let meta_raw = fs::read_to_string(&meta_path)
                .map_err(|e| format!("Failed to read {}: {e}", meta_path.display()))?;
            let parsed: Map<String, Value> = serde_json::from_str(&meta_raw)
                .map_err(|e| format!("Invalid JSON in {}: {e}", meta_path.display()))?;
            (&meta_path, parsed)
        } else {
            (&manifest_path, manifest.clone())
        };

        let item_id = plugin_dir
            .file_name()
            .and_then(|s| s.to_str())
            .ok_or_else(|| format!("Invalid dir name: {}", plugin_dir.display()))?;
        validate_id(&manifest_path, item_id)?;

        let name_zh = json_str(&meta, "name_zh");
        let name_en = json_str(&meta, "name_en");
        let desc_zh = json_str(&meta, "description_zh");
        let desc_en = json_str(&meta, "description_en");
        let cat_zh = json_str(&meta, "category_zh");
        let cat_en = json_str(&meta, "category_en");
        require_non_empty(
            source_path,
            &[
                ("name_zh", &name_zh),
                ("name_en", &name_en),
                ("description_zh", &desc_zh),
                ("description_en", &desc_en),
                ("category_zh", &cat_zh),
                ("category_en", &cat_en),
            ],
        )?;

        items.push(json!({
            "id": item_id,
            "kind": "plugin",
            "name": json_opt(&manifest, "name").unwrap_or_else(|| name_en.clone()),
            "name_zh": name_zh,
            "name_en": name_en,
            "description": json_opt(&manifest, "description").unwrap_or_else(|| desc_en.clone()),
            "description_zh": desc_zh,
            "description_en": desc_en,
            "category": json_opt(&meta, "category").unwrap_or_else(|| cat_en.clone()),
            "category_zh": cat_zh,
            "category_en": cat_en,
            "version": json_opt(&manifest, "version")
                .or_else(|| json_opt(&meta, "version"))
                .unwrap_or_else(|| "1.0.0".into()),
            "author": json_opt(&meta, "author").unwrap_or_else(|| "codex-native".into()),
            "path": to_posix_relative(root, &manifest_path)?,
            "repository": json_opt(&meta, "repository"),
            "tags": json_tags(&meta, "tags"),
            "mcp": Value::Null,
        }));
    }
    Ok(items)
}

fn utc_iso8601_now() -> String {
    let secs = SystemTime::now()
        .duration_since(UNIX_EPOCH)
        .map(|d| d.as_secs() as i64)
        .unwrap_or(0);
    let days = secs.div_euclid(86_400);
    let rem = secs.rem_euclid(86_400);
    let hour = rem / 3_600;
    let minute = (rem % 3_600) / 60;
    let second = rem % 60;

    // Howard Hinnant's civil-from-days algorithm (UTC).
    let z = days + 719_468;
    let era = if z >= 0 { z } else { z - 146_096 } / 146_097;
    let doe = z - era * 146_097;
    let yoe = (doe - doe / 1_460 + doe / 36_524 - doe / 146_096) / 365;
    let y = yoe + era * 400;
    let doy = doe - (365 * yoe + yoe / 4 - yoe / 100);
    let mp = (5 * doy + 2) / 153;
    let day = doy - (153 * mp + 2) / 5 + 1;
    let month = mp + if mp < 10 { 3 } else { -9 };
    let year = y + if month <= 2 { 1 } else { 0 };

    format!("{year:04}-{month:02}-{day:02}T{hour:02}:{minute:02}:{second:02}Z")
}

fn build_index(root: &Path, generated_at: Option<&str>) -> Result<Value, String> {
    let mut items = Vec::new();
    items.extend(collect_skills(root)?);
    items.extend(collect_mcp(root)?);
    items.extend(collect_plugins(root)?);
    items.extend(collect_markdown_profiles(root, "agents", "agent")?);
    items.extend(collect_markdown_profiles(root, "prompts", "prompt")?);

    let mut seen: HashSet<(String, String)> = HashSet::new();
    for item in &items {
        let kind = item.get("kind").and_then(Value::as_str).unwrap_or_default().to_string();
        let id = item.get("id").and_then(Value::as_str).unwrap_or_default().to_string();
        if !seen.insert((kind.clone(), id.clone())) {
            return Err(format!("Duplicate item ({kind}, {id})"));
        }
    }

    items.sort_by(|a, b| {
        let ka = a.get("kind").and_then(Value::as_str).unwrap_or_default();
        let kb = b.get("kind").and_then(Value::as_str).unwrap_or_default();
        let ia = a.get("id").and_then(Value::as_str).unwrap_or_default();
        let ib = b.get("id").and_then(Value::as_str).unwrap_or_default();
        (ka, ia).cmp(&(kb, ib))
    });

    let ts = generated_at
        .map(str::to_string)
        .unwrap_or_else(utc_iso8601_now);

    Ok(json!({
        "schema_version": 1,
        "name": "Codex Native Curated Marketplace",
        "name_zh": "Codex Native 官方精选市场",
        "name_en": "Codex Native Curated Marketplace",
        "description": "Curated bilingual skills, MCP presets, plugins, subagents, and prompt templates for Codex Native.",
        "description_zh": "为 Codex Native 精选的双语技能、MCP 预设、插件、子代理与斜杠命令模板仓库。",
        "description_en": "Curated bilingual skills, MCP presets, plugins, subagents, and prompt templates for Codex Native.",
        "repository": DEFAULT_REPO_URL,
        "generated_at": ts,
        "items": items,
    }))
}

fn default_marketplace_root() -> PathBuf {
    let manifest_dir = Path::new(env!("CARGO_MANIFEST_DIR"));
    if let Some(root) = manifest_dir.parent().and_then(|p| p.parent()) {
        if root.join("skills").exists() || root.join("marketplace.json").exists() {
            return root.to_path_buf();
        }
    }
    env::current_dir().unwrap_or_else(|_| PathBuf::from("."))
}

fn run() -> Result<(), String> {
    let mut check = false;
    let mut root: Option<PathBuf> = None;

    let mut args = env::args().skip(1);
    while let Some(arg) = args.next() {
        match arg.as_str() {
            "--check" => check = true,
            "--root" => {
                let next = args
                    .next()
                    .ok_or_else(|| "--root requires a directory path".to_string())?;
                root = Some(PathBuf::from(next));
            }
            other => return Err(format!("Unknown argument: {other}")),
        }
    }

    let root = root.unwrap_or_else(default_marketplace_root);
    let index_path = root.join("marketplace.json");

    let existing_data: Option<Value> = if index_path.exists() {
        let raw = fs::read_to_string(&index_path)
            .map_err(|e| format!("Failed to read {}: {e}", index_path.display()))?;
        Some(
            serde_json::from_str(&raw)
                .map_err(|e| format!("Invalid JSON in {}: {e}", index_path.display()))?,
        )
    } else {
        None
    };

    let existing_ts = existing_data
        .as_ref()
        .and_then(|v| v.get("generated_at"))
        .and_then(Value::as_str);

    if check {
        let Some(ref existing) = existing_data else {
            return Err(format!(
                "{} does not exist. Run cargo run --manifest-path tools/build-index/Cargo.toml first.",
                index_path.display()
            ));
        };
        let fresh = build_index(&root, existing_ts)?;
        if &fresh != existing {
            return Err(format!(
                "{} is out of date with asset files. Run cargo run --manifest-path tools/build-index/Cargo.toml.",
                index_path.display()
            ));
        }
        let count = fresh
            .get("items")
            .and_then(Value::as_array)
            .map(|a| a.len())
            .unwrap_or(0);
        println!("OK: {count} curated entries validated cleanly.");
        return Ok(());
    }

    if let Some(ref existing) = existing_data {
        let candidate = build_index(&root, existing_ts)?;
        if &candidate == existing {
            let count = candidate
                .get("items")
                .and_then(Value::as_array)
                .map(|a| a.len())
                .unwrap_or(0);
            println!("Unchanged: {} ({count} entries).", index_path.display());
            return Ok(());
        }
    }

    let fresh = build_index(&root, None)?;
    let count = fresh
        .get("items")
        .and_then(Value::as_array)
        .map(|a| a.len())
        .unwrap_or(0);
    let pretty = serde_json::to_string_pretty(&fresh)
        .map_err(|e| format!("Failed to serialize marketplace.json: {e}"))?;
    fs::write(&index_path, format!("{pretty}\n"))
        .map_err(|e| format!("Failed to write {}: {e}", index_path.display()))?;
    println!("Generated {} with {count} curated entries.", index_path.display());
    Ok(())
}

fn main() -> ExitCode {
    match run() {
        Ok(()) => ExitCode::SUCCESS,
        Err(err) => {
            eprintln!("ERROR: {err}");
            ExitCode::FAILURE
        }
    }
}
