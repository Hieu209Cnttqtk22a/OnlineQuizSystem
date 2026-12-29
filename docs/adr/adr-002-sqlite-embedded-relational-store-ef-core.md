# ADR-002: SQLite Embedded Relational Store + EF Core

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

- **Status:** Accepted in source report (ADR-02); Clean layer mapping is implementation refinement, not proof of delivered code.
- **Date:** 2026-12-27 (document baseline)
- **Deciders:** Group 07, with PO acceptance on subsequent scope changes.
- **Related:** [ADR index](index.md), [System Architecture](../system-architecture.md), [Business Analysis](../business-analysis.md)

## Context
Six normalized tables with publish/attempt guards and backup parity were executed in SQLite 3.55.0. Solo development should not require separate DB server.

## Decision
Use SQLite via EF Core. PRAGMA foreign_keys=ON; migration-managed CHECK, FK, partial unique index, triggers/view. Verify online backup+restore parity.

## Alternatives rejected
SQL Server/external RDBMS cluster at MVP stage.

## Consequences and controls
Simple single-file DB; concurrency is write-serialized and backup/migration discipline required.

## Compliance / evidence
- Reference actual ADR/US/BR IDs in implementation comments and tests where helpful.
- New code must be verified by real C# build/SQLite/HTTP tests and reviewed by PO.
- Any change contradicting this ADR requires a new superseding decision (not a silent in-place reversal).
