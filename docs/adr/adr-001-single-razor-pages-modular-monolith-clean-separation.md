# ADR-001: Single Razor Pages Modular Monolith + Clean Separation

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

- **Status:** Accepted in source report (ADR-01); Clean layer mapping is implementation refinement, not proof of delivered code.
- **Date:** 2026-12-27 (document baseline)
- **Deciders:** Group 07, with PO acceptance on subsequent scope changes.
- **Related:** [ADR index](index.md), [System Architecture](../system-architecture.md), [Business Analysis](../business-analysis.md)

## Context
A single developer with 12h/week needs a simple testable web deployment; the report chooses Razor Pages monolith over React SPA + REST microservices.

## Decision
Use single ASP.NET Core Razor Pages web host. Separate Domain/Application/Infrastructure/Web .NET projects as an implementation of Core/Common Data/Feature responsibilities. Web handles HTTP and UI only.

## Alternatives rejected
SPA + separate REST backend; microservices; logic-heavy PageModels.

## Consequences and controls
One deployable website; direct DI, reduced CORS/build overhead. More careful assembly boundaries needed.

## Compliance / evidence
- Reference actual ADR/US/BR IDs in implementation comments and tests where helpful.
- New code must be verified by real C# build/SQLite/HTTP tests and reviewed by PO.
- Any change contradicting this ADR requires a new superseding decision (not a silent in-place reversal).
