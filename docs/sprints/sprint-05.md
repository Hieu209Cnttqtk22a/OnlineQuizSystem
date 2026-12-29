# Sprint 05 — Detailed Plan and Acceptance

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Baseline
- **Sprint:** S5 (2 weeks); **Release:** R3.
- **Stories:** US06, US12 — **8.5 PPS**.
- **Velocity provisional cap:** 11 PPS / Sprint; Lead Developer: 24 hours per 2-week Sprint.
- **Sprint Goal:** Finish Draft Question Editing, Teacher Results and regression/acceptance across US01–US12.
- **Demo/UAT acceptance:** Edit only Draft, Published SQL/web lock, teacher results for >=2 students/3 Attempts, full 12-story regression and PO release acceptance.
- **Scope boundary:** No new features; run full regression before final release review and update PR/SCR-15 handover.

## 2. Dependencies and sequencing
| US | PPS | Dependency | Exit evidence |
|---|---|---|---|
| US06 | 4.5 | US05/R1 key lock | Q13; Q18–Q20; concurrency/ownership tests bổ sung |
| US12 | 4.0 | Existing earlier Sprint baseline | Q26; ownership test; reporting projection test |

## 3. Dev task breakdown
**P#-## là task decomposition đề xuất từ bản đặc tả, KHÔNG phải task ID hay số giờ đã được phê duyệt trong báo cáo.** PO/Dev/SM cần re-estimate tại Sprint Planning; mọi micro-task nên <=4h.

| Task | US/Area | Work | Est. Dev h | Owner |
|---|---|---|---|---|
| P5-01 | US06 | EditDraftQuestion UseCase + ownership guard | 3.0 | Dev |
| P5-02 | US06 | Change correct key transaction safely | 3.0 | Dev |
| P5-03 | US06 | Teacher edit PageModel + form | 3.0 | Dev |
| P5-04 | US06 | Q13/Q18..20 and Edit-vs-Publish race tests | 3.0 | Dev |
| P5-05 | US12 | Teacher result query via shared view | 2.0 | Dev |
| P5-06 | US12 | Result table UI and owner scoping | 2.0 | Dev |
| P5-07 | US12 | Q26/class review tests + unauthorized access | 2.0 | Dev |
| P5-08 | Release | Full regression, backup/restore, PO/UAT evidence | 2.0 | Dev |
| P5-09 | Buffer | Reserve for final fixes | 4.0 | Dev |

**Dev planned breakdown:** 20.0 h build/test + 4.0 h buffer = **24.0 h** (cap: 24h).

## 4. Test / verification sequence
1. Create clean SQLite test fixture with migrations and foreign_keys=ON.
2. Run Domain/Application unit tests touching sprint US.
3. Run SQLite integration covering relevant Q assertions and any new proposed negative test.
4. Run actual Razor HTTP integration for role/cookie/antiforgery/ownership where applicable.
5. Demo implemented screens and capture test command output/PR/CI run.
6. PO reviews each US AC; do not mark Done until complete.

## 5. Blockers / risk handling
Edit/Publish race, IDOR in results, delayed DoD/release evidence. Follow WA-2: same-day Yellow Flag when task overrun >20% or blocked >4 working hours; regular Tue/Fri RAG updates.

## 6. Sprint review template (fill only after execution)
| US | Demo URL/screen | Tests/CI | PR/commit | PO Accept/Fix | Status |
|---|---|---|---|---|---|
| US06 | PENDING | NOT RUN | PENDING | PENDING | Todo |
| US12 | PENDING | NOT RUN | PENDING | PENDING | Todo |
