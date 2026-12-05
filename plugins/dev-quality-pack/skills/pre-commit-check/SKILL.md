---
name: pre-commit-check
name_zh: 提交前全量自检
name_en: Pre-Commit Check
description: Run formatting, lint, debug-print checks, and targeted unit tests before committing staged changes.
description_zh: 在提交代码前自动排查调试残留、格式规范、潜在空指针与目标单元测试状态。
description_en: Run formatting, lint, debug-print checks, and targeted unit tests before committing staged changes.
---

# Pre-Commit Check / 提交前全量自检

Before finalizing a commit:

1. Inspect `git diff --cached` (or `git diff`) for leftover debug prints (`println!`, `dbg!`, `console.log`), unused imports, and hardcoded secrets.
2. Run project formatters and linters scoped to modified crates/packages.
3. Run targeted tests covering modified behavior and confirm everything passes cleanly.
