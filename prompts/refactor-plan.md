---
name: refactor-plan
name_zh: 安全重构方案
name_en: Safe Refactor Plan
description: Design an incremental, behavior-preserving refactoring roadmap with clear boundaries and verification gates.
description_zh: 为目标模块设计渐进式、保持外部行为不变的重构路线图，并明确边界与回归验证关卡。
description_en: Design an incremental, behavior-preserving refactoring roadmap with clear boundaries and verification gates.
category: Architecture
category_zh: 架构重构
category_en: Architecture
version: 1.0.0
author: codex-native
tags:
  - refactor
  - architecture
  - planning
---

Analyze the module or symbol in `$ARGUMENTS` and prepare an incremental refactoring plan:

1. Map existing callers, shared invariants, and implicit coupling.
2. Break the refactor into small, reversible steps that keep compilation and tests green at each step.
3. Highlight edge cases and verification checks required before merging.
