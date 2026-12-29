# Sprint 02 — Detailed Plan and Acceptance

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Baseline
- **Sprint:** S2 (2 weeks); **Release:** R1.
- **Stories:** US05, US07 — **9.5 PPS**.
- **Velocity provisional cap:** 11 PPS / Sprint; Lead Developer: 24 hours per 2-week Sprint.
- **Sprint Goal:** Teacher adds 4-choice MCQs with exactly one key and publishes locked Quiz.
- **Demo/UAT acceptance:** At least one fully valid MCQ allows Publish; zero-question/incomplete quiz rejects; once Published content/keys/status immutable.
- **Scope boundary:** US06 full editing belongs S5; AddQuestion and Publish are S2 deliverables.

## 2. Dependencies and sequencing
| US | PPS | Dependency | Exit evidence |
|---|---|---|---|
| US05 | 5.0 | Existing earlier Sprint baseline | TC05-01..02; Q11–Q12 |
| US07 | 4.5 | Existing earlier Sprint baseline | TC07-01..04; Q10,Q14,Q16,Q18–Q20 |

## 3. Dev task breakdown
**P#-## là task decomposition đề xuất từ bản đặc tả, KHÔNG phải task ID hay số giờ đã được phê duyệt trong báo cáo.** PO/Dev/SM cần re-estimate tại Sprint Planning; mọi micro-task nên <=4h.

| Task | US/Area | Work | Est. Dev h | Owner |
|---|---|---|---|---|
| P2-01 | US05 | Add Domain Question/Choice invariants | 3.0 | Dev |
| P2-02 | US05 | EF Question/Choice mappings + partial unique index | 3.0 | Dev |
| P2-03 | US05 | Implement AddQuestion UseCase + transaction | 3.0 | Dev |
| P2-04 | US05 | Teacher MCQ Create form with one correct radio | 3.0 | Dev |
| P2-05 | US05 | Q11/Q12 + negative key tests | 2.0 | Dev |
| P2-06 | US07 | Publish policy + handler + required triggers | 3.0 | Dev |
| P2-07 | US07 | Q10/Q14/Q16/Q18–Q20 regression | 2.0 | Dev |
| P2-08 | Smoke | Review/PR/PO demo and verify full R1 smoke | 2.0 | Dev |
| P2-09 | Buffer | Reserve for schema/trigger rework | 3.0 | Dev |

**Dev planned breakdown:** 21.0 h build/test + 3.0 h buffer = **24.0 h** (cap: 24h).

## 4. Test / verification sequence
1. Create clean SQLite test fixture with migrations and foreign_keys=ON.
2. Run Domain/Application unit tests touching sprint US.
3. Run SQLite integration covering relevant Q assertions and any new proposed negative test.
4. Run actual Razor HTTP integration for role/cookie/antiforgery/ownership where applicable.
5. Demo implemented screens and capture test command output/PR/CI run.
6. PO reviews each US AC; do not mark Done until complete.

## 5. Blockers / risk handling
R-04 key drift, incomplete publish, EF migration trigger mismatch. Follow WA-2: same-day Yellow Flag when task overrun >20% or blocked >4 working hours; regular Tue/Fri RAG updates.

## 6. Sprint review template (fill only after execution)
| US | Demo URL/screen | Tests/CI | PR/commit | PO Accept/Fix | Status |
|---|---|---|---|---|---|
| US05 | PENDING | NOT RUN | PENDING | PENDING | Todo |
| US07 | PENDING | NOT RUN | PENDING | PENDING | Todo |
