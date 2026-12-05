---
name: release-changelog
name_zh: 发版变更日志生成
name_en: Release Changelog
description: Summarize commits and PR diffs into clean bilingual release notes grouped by features, fixes, and breaking changes.
description_zh: 将提交记录与 PR 变更整理为结构清晰的中英文发版说明（新特性、缺陷修复、破坏性变更）。
description_en: Summarize commits and PR diffs into clean bilingual release notes grouped by features, fixes, and breaking changes.
category: Release & Docs
category_zh: 发布与文档
category_en: Release & Docs
version: 1.0.0
author: codex-native
tags:
  - changelog
  - release
  - git
---

# Release Changelog / 发版变更日志生成

Collect git history between the previous tag (or base branch) and `HEAD` to craft accurate user-facing release notes:

1. Inspect `git log <base>..HEAD --oneline` and summarize actual diffs—never invent unverified changes.
2. Group items into **Features / 新增功能**, **Bug Fixes / 问题修复**, **Performance & UX / 性能与体验优化**, and **Breaking Changes / 破坏性变更**.
3. Highlight upgrade steps or configuration migrations when applicable.
