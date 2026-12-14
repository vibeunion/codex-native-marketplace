---
name: openxml-word-pro
name_zh: OpenXML 出版级 Word 排版与模板工程
name_en: OpenXML Publication-Grade Word Authoring
description: Author executive reports, formal government/legal documents, technical whitepapers, and filled corporate .docx templates using the .NET NativeAOT OpenXML MCP tools (docx_create, docx_fill_template, docx_validate, docx_sanitize).
description_zh: 使用 .NET NativeAOT OpenXML MCP 工具集（docx_create、docx_fill_template、docx_validate、docx_sanitize）生成出版级 Word (.docx) 商业报告、红头/公文规范文档、学术三线表白皮书及企业模板填充与脱敏交付件。
description_en: Author executive reports, formal government/legal documents, technical whitepapers, and filled corporate .docx templates using the .NET NativeAOT OpenXML MCP tools (docx_create, docx_fill_template, docx_validate, docx_sanitize).
category: Office & Documents
category_zh: 文档与办公
category_en: Office & Documents
version: 1.0.1
author: vibeunion
tags: [openxml, word, docx, office, typography]
---

# OpenXML Publication-Grade Word Authoring / 出版级 Word 排版指南

When the user asks to create, format, fill, inspect, sanitize, or validate a Microsoft Word (`.docx`) document, prefer the **`openxml-word`** MCP server tools (`mcp__codex_plugin-openxml-word*__docx_*` or `mcp__openxml-word__docx_*`) over ad-hoc Python/Node scripts or plain Markdown dumps.

## 1. Choosing the Right Tool & Typography Theme

- **New Word Document from Scratch (`docx_create`)**:
  Pick the theme matching the document genre:
  - `business-blue` (Default): Executive briefings, commercial proposals, architecture reviews, and client deliverables. Includes deep-navy headings (`#1B365D`), repeating dark-blue table headers, subtle zebra striping, and `PingFang SC` + `Calibri` dual-script font pairing.
  - `gov-formal`: Chinese formal/government notices, legal contracts, and official reports. Pairs `SimHei` headings with `FangSong` 12pt body text, 1.5x line spacing, crimson accent dividers, and automatic 2-character first-line paragraph indentation (`firstLineIndentChars: 2`).
  - `tech-slate`: Engineering RFCs, API manuals, incident postmortems, and deployment runbooks. Optimized for `code_block`, `callout`, and dense parameter tables.
  - `academic-clean`: Whitepapers, research reports, and quantitative analyses. Defaults tables to classic academic **three-line tables (`tableStyle: "three-line"`)**.

- **Existing Corporate Template (`docx_fill_template`)**:
  When the user provides a `.docx` template, NEVER recreate it from scratch (which loses corporate letterhead, watermarks, or custom Word styles).
  1. Call `docx_inspect` first to inspect existing paragraphs, placeholder tokens (`{{...}}`), and table indices.
  2. Call `docx_fill_template` with `textReplacements` (handles placeholders split across multiple Word XML runs), `tables` (clones template rows matching `anchor`), and `docxCells`.

- **Pre-Delivery Hygiene & Schema Check (`docx_sanitize` & `docx_validate`)**:
  - Before delivering an edited external `.docx`, call `docx_sanitize` to accept tracked revisions, strip internal review comments, and scrub author/company metadata.
  - Every `docx_create` call automatically runs Microsoft's `OpenXmlValidator` (Office 2019+ ECMA-376 schema). After complex `docx_fill_template` runs, call `docx_validate` to confirm `valid: true` and `errorCount: 0`.

## 2. Layout Best Practices for High-Craft Word Documents

1. **Use Native Structural Blocks Instead of Raw Text Walls**:
   - Add a `cover` object (`badge`, `title`, `subtitle`, `metadata` key-value pairs) and `toc: true` for formal reports exceeding 2 pages.
   - Set `headerText` (document title or confidentiality notice) and `footerText` (organization name); keep `pageNumbers: true` so live Word `PAGE` / `NUMPAGES` fields render automatically.
   - Present headline metrics at the top of executive summaries using `kpi_cards` (3–4 cards with `label`, `value`, and `delta`).
   - Highlight key decisions, risks, or constraints using `callout` blocks (`tone`: `"info"`, `"tip"`, `"warning"`, `"danger"`).
2. **Design Crisp Tables**:
   - Specify explicit column proportions via `columns: [{ "header": "...", "widthPct": 25, "align": "left" }, ...]` so narrow ID/numeric columns don't waste horizontal space and currency/numeric columns align `"right"`.
   - Use `richRows` with `colSpan` / `vMerge` (`"restart"` -> `"continue"`), `bold: true`, or custom `fill` for summary/subtotal rows.
3. **Avoid Raw AI Markdown Artifacts**:
   - Inline Markdown (`**bold**`, `*italic*`, `` `code` ``, `[label](https://...)`) inside `text` is automatically compiled into native Word runs and clickable hyperlinks—never wrap entire paragraphs in bold, and never leave raw ASCII box-drawing diagrams when a native `table`, `kpi_cards`, or embedded PNG `image` block communicates cleaner.
