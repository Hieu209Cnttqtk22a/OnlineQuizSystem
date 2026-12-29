# Architecture Decision Records (ADR) Index

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

ADR records exactly one significant choice. The report's **ADR-01..ADR-05** are preserved; file ID `ADR-001` is the same conceptual decision as report `ADR-01`. No JWT/API/mobile/MAUI ADR imported from demo source.

- [001 — Single Razor Pages Modular Monolith + Clean Separation](adr-001-single-razor-pages-modular-monolith-clean-separation.md) — ADR-01, accepted report baseline.
- [002 — SQLite Embedded Relational Store + EF Core](adr-002-sqlite-embedded-relational-store-ef-core.md) — ADR-02, accepted report baseline.
- [003 — Cookie Authentication + Server-Side RBAC](adr-003-cookie-authentication-server-side-rbac.md) — ADR-03, accepted report baseline.
- [004 — Draft-Only Editing and Permanent Published Lock](adr-004-draft-only-editing-and-permanent-published-lock.md) — ADR-04, accepted report baseline.
- [005 — Horizontal Slicing + Sprint 3 Seam Contract](adr-005-horizontal-slicing-sprint-3-seam-contract.md) — ADR-05, accepted report baseline.

## Change process
After implementation begins, do not rewrite accepted ADR semantics. New decision => new ADR with `Supersedes: ADR-00x`, explicit discussion of business impact, review and change log. In particular, moving to .NET 10 LTS is a candidate technical change, **not** an auto-approved replacement for the report .NET 8 baseline.
