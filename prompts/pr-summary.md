---
name: pr-summary
name_zh: PR 变更总结
name_en: PR Summary
description: Generate a concise Pull Request summary covering motivation, key file changes, risk areas, and verification results.
description_zh: 根据当前分支 diff 自动生成包含改动动机、核心文件、风险评估与验证结果的 PR 描述。
description_en: Generate a concise Pull Request summary covering motivation, key file changes, risk areas, and verification results.
category: Git & Review
category_zh: Git 与协作
category_en: Git & Review
version: 1.0.0
author: codex-native
tags:
  - pr
  - git
  - summary
---

Inspect `git status` and `git diff` against the base branch (or target `$ARGUMENTS`), then draft a clear PR summary:

- **What Changed / 变更摘要**: Concise bullet points grouped by module.
- **Why / 改动背景**: Problem solved or feature added.
- **Risk & Compatibility / 风险与兼容性**: Breaking changes, migrations, or edge cases.
- **Verification / 验证结果**: Exact commands run and observed output only.
