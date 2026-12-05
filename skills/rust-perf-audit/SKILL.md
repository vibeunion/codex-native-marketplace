---
name: rust-perf-audit
name_zh: Rust 性能审计
name_en: Rust Perf Audit
description: Audit Rust hot paths for unnecessary allocations, lock contention, blocking I/O in async code, and redundant clones.
description_zh: 审计 Rust 热点路径中的多余内存分配、锁竞争、异步阻塞 I/O 与冗余克隆。
description_en: Audit Rust hot paths for unnecessary allocations, lock contention, blocking I/O in async code, and redundant clones.
category: Performance
category_zh: 性能优化
category_en: Performance
version: 1.0.0
author: codex-native
tags:
  - rust
  - performance
  - profiling
---

# Rust Perf Audit / Rust 性能审计

Inspect target modules systematically for CPU and allocation bottlenecks before rewriting algorithms:

1. **String & Vec Allocations**: Flag `.to_string()`, `format!()`, and `Vec::new()` inside loops; prefer borrowing (`&str`, `Cow<'_, str>`), `with_capacity`, or buffer reuse.
2. **Clone & Lock Contention**: Inspect `Arc`/`Mutex`/`RwLock` guards held across `.await` or heavy computation; copy small data or drop guards early.
3. **Async Blocking**: Identify `std::fs`, synchronous `reqwest`/DB calls, or heavy regex/JSON parsing running on async executor threads without `spawn_blocking`.
4. **Algorithmic & Cache Locality**: Check `HashMap` hashing overhead, repeated sorting/scanning, and nested O(n^2) traversals.
5. **Verification Plan**: Propose concrete `cargo bench` or flamegraph targets and quantify expected wins without premature micro-optimizations.
