# ADR-003: Cookie Authentication + Server-Side RBAC

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

- **Status:** Accepted in source report (ADR-03); Clean layer mapping is implementation refinement, not proof of delivered code.
- **Date:** 2026-12-27 (document baseline)
- **Deciders:** Group 07, with PO acceptance on subsequent scope changes.
- **Related:** [ADR index](index.md), [System Architecture](../system-architecture.md), [Business Analysis](../business-analysis.md)

## Context
Server-rendered Razor Pages; no standalone SPA/API. Need secure roles/ownership and browser-protected sessions.

## Decision
Use ASP.NET Core signed HttpOnly Cookie Authentication, [Authorize] policies for Teacher/Student, anti-forgery on POST, owner checks in Use Cases and DB triggers.

## Alternatives rejected
Client-side role flag; JWT saved in localStorage; separate REST auth gateway.

## Consequences and controls
Minimal auth surface; cookie+CSRF protections, DataProtection key persistence and session lifetime management required.

## Compliance / evidence
- Reference actual ADR/US/BR IDs in implementation comments and tests where helpful.
- New code must be verified by real C# build/SQLite/HTTP tests and reviewed by PO.
- Any change contradicting this ADR requires a new superseding decision (not a silent in-place reversal).
