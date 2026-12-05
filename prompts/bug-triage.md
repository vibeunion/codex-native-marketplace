---
name: bug-triage
name_zh: 缺陷根因排查
name_en: Bug Triage
description: Reproduce an error or failing test, isolate the root cause with minimal hypotheses, and propose a verified fix.
description_zh: 复现报错或失败用例，通过最小假设定位根因并提出经过验证的修复方案。
description_en: Reproduce an error or failing test, isolate the root cause with minimal hypotheses, and propose a verified fix.
category: Debugging
category_zh: 调试排查
category_en: Debugging
version: 1.0.0
author: codex-native
tags:
  - debugging
  - triage
  - root-cause
---

Investigate the bug described in `$ARGUMENTS`:

1. Locate the failing path, stack trace, or regression test directly from observed files/output.
2. Separate symptoms from the root cause and verify the hypothesis before editing.
3. Suggest or apply the smallest clean fix plus a targeted regression test.
