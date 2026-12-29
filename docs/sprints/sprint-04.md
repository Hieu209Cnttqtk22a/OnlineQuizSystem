# Sprint 04 — Detailed Plan and Acceptance

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Baseline
- **Sprint:** S4 (2 weeks); **Release:** R2.
- **Stories:** US10, US11 — **8.0 PPS**.
- **Velocity provisional cap:** 11 PPS / Sprint; Lead Developer: 24 hours per 2-week Sprint.
- **Sprint Goal:** Submitted Attempt auto-grades accurately; Student sees score and chronological history.
- **Demo/UAT acceptance:** 4/5=80, 5/5=100, 3/5=60; Attempt Graded immutable; Student own newest-first history.
- **Scope boundary:** Teacher class-wide result review belongs S5; database Q26 alone does not make US12 done.

## 2. Dependencies and sequencing
| US | PPS | Dependency | Exit evidence |
|---|---|---|---|
| US10 | 4.0 | R1 published quiz | TC10-01..04; Q21,Q23–Q24; independent grading cross-check |
| US11 | 4.0 | R1 published quiz | Q25; history authorization integration |

## 3. Dev task breakdown
**P#-## là task decomposition đề xuất từ bản đặc tả, KHÔNG phải task ID hay số giờ đã được phê duyệt trong báo cáo.** PO/Dev/SM cần re-estimate tại Sprint Planning; mọi micro-task nên <=4h.

| Task | US/Area | Work | Est. Dev h | Owner |
|---|---|---|---|---|
| P4-01 | US10 | Grading domain calculations + rounding oracle | 3.0 | Dev |
| P4-02 | US10 | GradeAttempt UseCase + safe transition | 3.0 | Dev |
| P4-03 | US10 | Atomic grade persistence + state immutability | 3.0 | Dev |
| P4-04 | US10 | Q23/Q24 & concurrency/retry tests | 2.0 | Dev |
| P4-05 | US11 | Read model + shared v_attempt_summary view | 2.0 | Dev |
| P4-06 | US11 | Score/History UI + owner scoping | 2.0 | Dev |
| P4-07 | Regression | R01/R03/R04/US10 full smoke + UAT | 3.0 | Dev |
| P4-08 | Buffer | Reserve for grading/rounding fixes | 6.0 | Dev |

**Dev planned breakdown:** 18.0 h build/test + 6.0 h buffer = **24.0 h** (cap: 24h).

## 4. Test / verification sequence
1. Create clean SQLite test fixture with migrations and foreign_keys=ON.
2. Run Domain/Application unit tests touching sprint US.
3. Run SQLite integration covering relevant Q assertions and any new proposed negative test.
4. Run actual Razor HTTP integration for role/cookie/antiforgery/ownership where applicable.
5. Demo implemented screens and capture test command output/PR/CI run.
6. PO reviews each US AC; do not mark Done until complete.

## 5. Blockers / risk handling
Rounding drift, status concurrency, accidental exposure of other students data. Follow WA-2: same-day Yellow Flag when task overrun >20% or blocked >4 working hours; regular Tue/Fri RAG updates.

## 6. Sprint review template (fill only after execution)
| US | Demo URL/screen | Tests/CI | PR/commit | PO Accept/Fix | Status |
|---|---|---|---|---|---|
| US10 | PENDING | NOT RUN | PENDING | PENDING | Todo |
| US11 | PENDING | NOT RUN | PENDING | PENDING | Todo |
