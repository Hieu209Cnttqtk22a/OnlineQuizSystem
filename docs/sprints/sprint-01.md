# Sprint 01 — Detailed Plan and Acceptance

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Baseline
- **Sprint:** S1 (2 weeks); **Release:** R1.
- **Stories:** US01, US03, US04 — **11.0 PPS**.
- **Velocity provisional cap:** 11 PPS / Sprint; Lead Developer: 24 hours per 2-week Sprint.
- **Sprint Goal:** Teacher login, server-side RBAC, valid persistent Draft Quiz.
- **Demo/UAT acceptance:** Teacher creates Week 1 Math Quiz and Q as Draft; blanks fail; Student direct POST 403 + 0 writes; reload persists.
- **Scope boundary:** No grading/UI question editing required; establish module boundaries, DB migrations and test harness.

## 2. Dependencies and sequencing
| US | PPS | Dependency | Exit evidence |
|---|---|---|---|
| US01 | 3.5 | Existing earlier Sprint baseline | R01; Q01–Q03 (SQLite); HTTP integration: cookie/login |
| US03 | 3.5 | Existing earlier Sprint baseline | TC04-05 / R03; Q03–Q04 DB; HTTP 403 web integration chưa có bằng chứng trong report |
| US04 | 4.0 | US01/03 auth in S1 | TC04-01..05 / R04; Q04–Q09 |

## 3. Dev task breakdown
**T-001..T-013 là task ID/ước lượng từ Table 4.6 của báo cáo.** PO T-012 không tính vào giới hạn Dev 24h.

| Task | US/Area | Work | Est. Dev h | Owner |
|---|---|---|---|---|
| T-001 | Setup | Initialize ASP.NET Core / EF Core, foreign_keys=ON | 2.0 | Dev |
| T-002 | US01 | Create users table/password hashing/seed accounts | 2.0 | Dev |
| T-003 | US01 | Implement Login PageModel + Cookie auth | 2.5 | Dev |
| T-004 | US01 | Unit/SQLite login tests | 1.5 | Dev |
| T-005 | US03 | Configure Teacher/Student authorization policies | 2.0 | Dev |
| T-006 | US03 | DB teacher-only trigger and role CHECK | 1.5 | Dev |
| T-007 | US03 | R03/TC04-05 negative HTTP/DB tests | 1.5 | Dev |
| T-008 | US04 | quizzes table, trimmed title CHECK, Draft default | 1.5 | Dev |
| T-009 | US04 | Teacher Quiz list + Create Draft Razor form | 3.0 | Dev |
| T-010 | US04 | TC04-01..04 validation/reload tests | 2.0 | Dev |
| T-011 | Smoke | R01/R03/R04 regression + DoD D1–D6 | 1.5 | Dev |
| T-012 | UAT | Prepare PO UAT checklist and Level 3 review | - | PO cap |
| T-013 | Buffer | Contingency reserved for defects/rework | 3.0 | Dev |

**Dev planned breakdown:** 21.0 h build/test + 3.0 h buffer = **24.0 h** (cap: 24h).

## 4. Test / verification sequence
1. Create clean SQLite test fixture with migrations and foreign_keys=ON.
2. Run Domain/Application unit tests touching sprint US.
3. Run SQLite integration covering relevant Q assertions and any new proposed negative test.
4. Run actual Razor HTTP integration for role/cookie/antiforgery/ownership where applicable.
5. Demo implemented screens and capture test command output/PR/CI run.
6. PO reviews each US AC; do not mark Done until complete.

## 5. Blockers / risk handling
R-01 single Dev cap, R-05 title AC, R-06 bypass. Follow WA-2: same-day Yellow Flag when task overrun >20% or blocked >4 working hours; regular Tue/Fri RAG updates.

## 6. Sprint review template (fill only after execution)
| US | Demo URL/screen | Tests/CI | PR/commit | PO Accept/Fix | Status |
|---|---|---|---|---|---|
| US01 | PENDING | NOT RUN | PENDING | PENDING | Todo |
| US03 | PENDING | NOT RUN | PENDING | PENDING | Todo |
| US04 | PENDING | NOT RUN | PENDING | PENDING | Todo |
