# ADR-004: Draft-Only Editing and Permanent Published Lock

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

- **Status:** Accepted in source report (ADR-04); Clean layer mapping is implementation refinement, not proof of delivered code.
- **Date:** 2026-12-27 (document baseline)
- **Deciders:** Group 07, with PO acceptance on subsequent scope changes.
- **Related:** [ADR index](index.md), [System Architecture](../system-architecture.md), [Business Analysis](../business-analysis.md)

## Context
Changing key/question after a student answers causes historical score drift and grade disputes.

## Decision
Quiz Draft -> Published one-way. Require >=1 complete MCQ (4 choices, 1 key), lock stems/choices/keys and reject unpublish in Application and SQLite.

## Alternatives rejected
Allow live regrading, editable Published quiz.

## Consequences and controls
Auditability and deterministic grades; author cannot correct mistakes post-publish without post-MVP versioned quiz policy.

## Compliance / evidence
- Reference actual ADR/US/BR IDs in implementation comments and tests where helpful.
- New code must be verified by real C# build/SQLite/HTTP tests and reviewed by PO.
- Any change contradicting this ADR requires a new superseding decision (not a silent in-place reversal).
