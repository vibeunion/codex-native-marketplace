---
name: code-review-checklist
name_zh: 代码审查清单
name_en: Code Review Checklist
description: Structured diff review covering correctness, edge cases, concurrency safety, error handling, and test coverage.
description_zh: 结构化审查代码变更，覆盖逻辑正确性、边界条件、并发安全、错误处理与测试覆盖率。
description_en: Structured diff review covering correctness, edge cases, concurrency safety, error handling, and test coverage.
category: Engineering Quality
category_zh: 工程质量
category_en: Engineering Quality
version: 1.0.0
author: codex-native
tags:
  - review
  - quality
  - diff
---

# Code Review Checklist / 代码审查清单

Perform a disciplined, severity-ranked code review on the current diff or specified files:

- **Blocker / 阻塞问题**: Data loss, panics/unwraps in production paths, auth/permission bypasses, race conditions, resource leaks.
- **High / 高优缺陷**: Missing boundary checks, silent error swallowing, backward-incompatible API/schema mutations, UI freezes.
- **Medium / 中等建议**: Duplicated logic that diverges easily, overly broad locking, missing regression tests.
- **Output Format**: Group findings by severity, cite exact `file:line`, explain failure mode concisely, and finish with concrete verification commands.
