# Codex Native Marketplace (`codex-native-marketplace`)

Official / curated bilingual marketplace template repository for **Codex Native**.  
官方 / 精选双语扩展市场仓库模板，可直接推送到 GitHub（例如 `vibeunion/codex-native-marketplace`）供客户端拉取、检索与一键安装。

---

## 目录结构 / Repository Layout

```text
codex-native-marketplace/
├── marketplace.json                  # 自动生成的索引文件 / Auto-generated registry index
├── tools/
│   ├── build-index/                  # 纯 Rust 索引构建与校验工具 / Pure Rust index builder & validator (no Python/Node)
│   └── cnx-openxml/                  # .NET 10 NativeAOT 出版级 OpenXML Word/Office 引擎与 MCP 源码
├── .github/workflows/
│   ├── validate.yml                  # PR / Push 自动校验 / CI validation workflow
│   └── release-openxml.yml           # 多平台零依赖 NativeAOT 二进制构建与 GitHub Release 发布
├── skills/                           # 技能模板 / Bilingual Skills
│   └── <id>/SKILL.md
├── mcp/                              # MCP 预设模板 / MCP Server Templates
│   └── <id>.json
├── agents/                           # 子代理模板 / Subagent Profiles
│   └── <id>.md
├── prompts/                          # 斜杠命令模板 / Slash Command Prompts
│   └── <id>.md
└── plugins/                          # Codex 可选插件包 / Optional Codex Plugin Packs
    ├── dev-quality-pack/
    └── openxml-word/                 # .NET Native OpenXML Word 出版级排版可选插件 (MCP + Skill)
```

## 快速推送到 GitHub / Quick Setup

1. 将本 `marketplace/` 目录初始化为独立 Git 仓库并推送到 GitHub：
   ```bash
   cd marketplace
   git init
   git add .
   git commit -m "feat: initial curated bilingual marketplace"
   git branch -M main
   git remote add origin git@github.com:vibeunion/codex-native-marketplace.git
   git push -u origin main
   ```
2. 在 Codex Native 客户端的 **「技能与市场 / Skills & Market」** 页面点击刷新，即可拉取 `marketplace.json` 并一键安装技能、MCP、插件、子代理与命令模板（默认仓库为 `vibeunion/codex-native-marketplace`，也可在输入框中切换为任意 `owner/repo` 或 `owner/repo@branch`）。

## 新增条目与本地校验 / Adding Entries & Validation

所有条目的 `id` 需符合 `^[a-z0-9-]+$`，且必须提供完整的中英文名称、分类与描述（`name_zh` / `name_en`、`category_zh` / `category_en`、`description_zh` / `description_en`）。

新增或修改条目后，直接使用 Rust Cargo（无需 Python 或 Node.js）运行以下命令重新生成并校验 `marketplace.json`：

```bash
cargo run --manifest-path tools/build-index/Cargo.toml
cargo run --manifest-path tools/build-index/Cargo.toml -- --check
```
