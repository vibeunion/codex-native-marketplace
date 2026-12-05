---
name: ui-accessibility-audit
name_zh: 界面可访问性与文案审计
name_en: UI Accessibility & Copy Audit
description: Review desktop/web UI layouts for keyboard focus, contrast, truncating overflow, and consistent i18n localization.
description_zh: 审查桌面端与 Web 界面的键盘焦点、对比度、文本截断溢出及多语言 i18n 一致性。
description_en: Review desktop/web UI layouts for keyboard focus, contrast, truncating overflow, and consistent i18n localization.
category: UI & Design
category_zh: 界面与设计
category_en: UI & Design
version: 1.0.0
author: codex-native
tags:
  - ui
  - accessibility
  - i18n
---

# UI Accessibility & Copy Audit / 界面可访问性与文案审计

Inspect interactive views and form states across both light/dark themes and multiple locales:

1. Verify every button, input, and toggle has clear labels, tooltip/aria hints, and visible focus rings.
2. Check zero hardcoded single-language placeholders or validation strings remain untranslated across locales.
3. Verify long translated strings (German/Chinese/English length variance) wrap or ellipsize cleanly without clipping controls.
