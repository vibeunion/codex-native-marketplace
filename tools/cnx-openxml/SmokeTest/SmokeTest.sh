#!/usr/bin/env bash
set -euo pipefail

BIN_PATH="${1:?usage: SmokeTest.sh <path-to-cnx-openxml-binary>}"
RAW_WORK_DIR="$(mktemp -d "${TMPDIR:-/tmp}/cnx-openxml-smoke.XXXXXX")"
if command -v cygpath >/dev/null 2>&1; then
  WORK_DIR="$(cygpath -m "${RAW_WORK_DIR}")"
else
  WORK_DIR="${RAW_WORK_DIR}"
fi
trap 'rm -rf "${RAW_WORK_DIR}"' EXIT INT TERM

echo "[1/5] Checking --version..."
"${BIN_PATH}" --version

# Minimal valid 2x2 PNG (base64)
PNG_B64="iVBORw0KGgoAAAANSUhEUgAAAAIAAAACCAIAAAD91JpzAAAADklEQVR4nGP4z8DAwMAAAzAB/V7+X6AAAAAASUVORK5CYII="

cat > "${WORK_DIR}/report-spec.json" <<EOF
{
  "theme": "business-blue",
  "title": "2026 Q4 核心架构与交付质量报告",
  "subtitle": "Codex Native OpenXML 引擎自动化验收样张",
  "author": "VibeUnion Engineering",
  "headerText": "VibeUnion 技术白皮书 · 内部评审",
  "footerText": "Codex Native OpenXML v1.0",
  "pageNumbers": true,
  "toc": true,
  "cover": {
    "badge": "ARCHITECTURE REPORT",
    "title": "2026 Q4 核心架构与交付质量报告",
    "subtitle": "零运行时依赖 .NET 10 NativeAOT OpenXML 出版级排版实测",
    "metadata": [
      { "key": "编制部门", "value": "VibeUnion 核心平台组" },
      { "key": "文档版本", "value": "v1.0.0-release" },
      { "key": "校验标准", "value": "ECMA-376 Office 2019+" }
    ]
  },
  "blocks": [
    { "type": "heading", "level": 1, "text": "1. 核心交付指标概览" },
    {
      "type": "kpi_cards",
      "cards": [
        { "label": "端到端通过率", "value": "100%", "delta": "17/17 实机巡检" },
        { "label": "冷启动耗时", "value": "11 ms", "delta": "NativeAOT 零 JIT" },
        { "label": "Schema 错误数", "value": "0", "delta": "OpenXmlValidator" }
      ]
    },
    {
      "type": "paragraph",
      "text": "本报告由 **cnx-openxml** 原生生成，支持行内 \`代码高亮\`、*斜体强调*、~~废弃标记~~以及真实超链接 [Codex Native 仓库](https://github.com/vibeunion/codex-native)。"
    },
    {
      "type": "callout",
      "tone": "tip",
      "title": "排版质量门禁",
      "text": "所有生成的 .docx 均在落盘后自动通过 Microsoft OpenXmlValidator 严格校验，确保在 Word、WPS 与 macOS Pages 中零报错打开。"
    },
    { "type": "heading", "level": 2, "text": "1.1 模块基准对比（斑马纹表格 + 合并汇总行）" },
    {
      "type": "table",
      "tableStyle": "zebra",
      "columns": [
        { "header": "子系统", "widthPct": 28, "align": "left" },
        { "header": "技术栈", "widthPct": 42, "align": "left" },
        { "header": "体积 / 耗时", "widthPct": 30, "align": "right" }
      ],
      "richRows": [
        [
          { "text": "OpenXML Word 引擎", "bold": true },
          { "text": ".NET 10 NativeAOT + OpenXml 3.5.1" },
          { "text": "11 ms", "align": "right" }
        ],
        [
          { "text": "盲中继守护进程" },
          { "text": "Rust + AES-256-GCM + SQLite WAL" },
          { "text": "3.2 ms", "align": "right" }
        ],
        [
          { "text": "合计验收结论", "bold": true, "colSpan": 2, "fill": "EFF6FF" },
          { "text": "全部达标", "bold": true, "align": "right", "fill": "EFF6FF", "color": "1B365D" }
        ]
      ]
    },
    { "type": "heading", "level": 2, "text": "1.2 学术三线表与多级清单一览" },
    {
      "type": "table",
      "tableStyle": "three-line",
      "headers": ["指标项", "基线版本", "NativeAOT 插件版"],
      "rows": [
        ["跨页表头重复", "不支持", "原生 w:tblHeader"],
        ["目录与大纲级别", "纯文本", "原生 TOC 域 + OutlineLevel"]
      ]
    },
    {
      "type": "ordered_list",
      "richItems": [
        {
          "text": "第一阶段：完成 **ECMA-376** 样式表与页眉页脚动态页码域构建",
          "children": [
            { "text": "验证中英双字体绑定（PingFang SC / SimHei + Calibri / Times New Roman）" },
            { "text": "验证图片自动读取宽高比与版心自适应缩放" }
          ]
        },
        { "text": "第二阶段：完成 MCP Stdio 零反射服务协议联调" }
      ]
    },
    {
      "type": "code_block",
      "language": "json",
      "code": "{\n  \"tool\": \"docx_create\",\n  \"theme\": \"business-blue\",\n  \"valid\": true\n}"
    },
    {
      "type": "image",
      "dataBase64": "${PNG_B64}",
      "maxWidthMm": 40,
      "caption": "图 1-1：架构示意图自适应内嵌样本"
    },
    {
      "type": "signature",
      "leftParty": "甲方：企业文档需求方",
      "rightParty": "乙方：VibeUnion 技术团队",
      "dateText": "2026 年 12 月 13 日"
    }
  ]
}
EOF

echo "[2/5] Testing CLI export-docx + validate..."
"${BIN_PATH}" export-docx --spec "${WORK_DIR}/report-spec.json" --output "${WORK_DIR}/report.docx"
"${BIN_PATH}" validate --input "${WORK_DIR}/report.docx"
"${BIN_PATH}" extract --input "${WORK_DIR}/report.docx" --max-chars 500 >/dev/null
"${BIN_PATH}" sanitize --input "${WORK_DIR}/report.docx" --output "${WORK_DIR}/report-clean.docx" >/dev/null
"${BIN_PATH}" validate --input "${WORK_DIR}/report-clean.docx"

echo "[3/5] Testing template fill on generated .docx..."
cat > "${WORK_DIR}/tpl-spec.json" <<'EOF'
{
  "theme": "gov-formal",
  "title": "项目交付确认函（{{client_name}}）",
  "blocks": [
    { "type": "paragraph", "text": "兹确认 {{client_name}} 二期工程已于 {{delivery_date}} 完成全量验收。" },
    {
      "type": "table",
      "headers": ["交付模块", "状态"],
      "rows": [["{{#items}}{{item_name}}", "{{item_status}}"]]
    }
  ]
}
EOF
"${BIN_PATH}" export-docx --spec "${WORK_DIR}/tpl-spec.json" --output "${WORK_DIR}/template.docx"

cat > "${WORK_DIR}/fill-spec.json" <<'EOF'
{
  "textReplacements": {
    "{{client_name}}": "星谷智能科技",
    "{{delivery_date}}": "2026-12-13"
  },
  "tables": [
    {
      "anchor": "{{#items}}",
      "rows": [
        { "{{item_name}}": "OpenXML Word 引擎", "{{item_status}}": "已上线" },
        { "{{item_name}}": "MCP Stdio 桥接器", "{{item_status}}": "已验收" }
      ]
    }
  ]
}
EOF
"${BIN_PATH}" fill --input "${WORK_DIR}/template.docx" --spec "${WORK_DIR}/fill-spec.json" --output "${WORK_DIR}/filled.docx"
"${BIN_PATH}" validate --input "${WORK_DIR}/filled.docx"

echo "[4/5] Testing MCP stdio JSON-RPC initialize, tools/list, and tools/call..."
MCP_OUT_DOCX="${WORK_DIR}/mcp-created.docx"
cat > "${WORK_DIR}/mcp-requests.jsonl" <<EOF
{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2024-11-05","capabilities":{},"clientInfo":{"name":"smoke","version":"1.0"}}}
{"jsonrpc":"2.0","method":"notifications/initialized","params":{}}
{"jsonrpc":"2.0","id":2,"method":"tools/list","params":{}}
{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"docx_create","arguments":{"output_path":"${MCP_OUT_DOCX}","theme":"academic-clean","title":"MCP 学术三线表测试","markdown":"# 摘要\n\n本文验证 **MCP Stdio** 原生三线表生成。\n\n| 模型 | 准确率 | 延迟 |\n| :--- | :---: | ---: |\n| NativeAOT | 99.8% | 11ms |"}}}
EOF

MCP_RESPONSES="$("${BIN_PATH}" mcp < "${WORK_DIR}/mcp-requests.jsonl")"
printf '%s\n' "${MCP_RESPONSES}" | grep -q '"serverInfo":{"name":"cnx-openxml"' || { echo "MCP initialize check failed: ${MCP_RESPONSES}" >&2; exit 1; }
printf '%s\n' "${MCP_RESPONSES}" | grep -q '"name":"docx_create"' || { echo "MCP tools/list check failed: ${MCP_RESPONSES}" >&2; exit 1; }
printf '%s\n' "${MCP_RESPONSES}" | grep -q '"isError":false' || { echo "MCP tools/call check failed: ${MCP_RESPONSES}" >&2; exit 1; }
"${BIN_PATH}" validate --input "${MCP_OUT_DOCX}"

echo "[5/5] All CLI + OpenXmlValidator + MCP stdio smoke checks PASSED."
