# ADR-005: Horizontal Slicing + Sprint 3 Seam Contract

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

- **Status:** Accepted in source report (ADR-05); Clean layer mapping is implementation refinement, not proof of delivered code.
- **Date:** 2026-12-27 (document baseline)
- **Deciders:** Group 07, with PO acceptance on subsequent scope changes.
- **Related:** [ADR index](index.md), [System Architecture](../system-architecture.md), [Business Analysis](../business-analysis.md)

## Context
12 US / 48 PPS across 5 two-week sprints; Submit in S3 and live grade S4 presents integration risk.

## Decision
R1 S1–S2 authoring, R2 S3–S4 taking/grading, R3 S5 draft editing/review; explicit stubbed seam-contract test in S3.

## Alternatives rejected
Big bang implementation after week 9.

## Consequences and controls
Incremental feedback, clear per-sprint acceptance, intermediate S3 Submitted without grading until S4.

## Compliance / evidence
- Reference actual ADR/US/BR IDs in implementation comments and tests where helpful.
- New code must be verified by real C# build/SQLite/HTTP tests and reviewed by PO.
- Any change contradicting this ADR requires a new superseding decision (not a silent in-place reversal).
