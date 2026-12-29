# Sprint 03 — Detailed Plan and Acceptance

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Baseline
- **Sprint:** S3 (2 weeks); **Release:** R2.
- **Stories:** US02, US08, US09 — **11.0 PPS**.
- **Velocity provisional cap:** 11 PPS / Sprint; Lead Developer: 24 hours per 2-week Sprint.
- **Sprint Goal:** Student can logout, browse only Published and submit Attempt into Submitted state with verified seam.
- **Demo/UAT acceptance:** Student catalog excludes Draft, direct Draft take denied, 5 choices save atomically, Attempt Submitted; logout revokes current cookie.
- **Scope boundary:** MANDATORY Stubbed Seam/Contract Test in S3. Do not mark US10 done or show a fake final Graded score.

## 2. Dependencies and sequencing
| US | PPS | Dependency | Exit evidence |
|---|---|---|---|
| US02 | 3.0 | R1 published quiz | Web integration: logout, challenge, no auth reuse (chưa có Q riêng) |
| US08 | 3.0 | R1 published quiz | TC08-01..02; Q15,Q17; web direct URL |
| US09 | 5.0 | R1 published quiz | TC08-01..02; Q15,Q21–Q22; seam-contract test S3 |

## 3. Dev task breakdown
**P#-## là task decomposition đề xuất từ bản đặc tả, KHÔNG phải task ID hay số giờ đã được phê duyệt trong báo cáo.** PO/Dev/SM cần re-estimate tại Sprint Planning; mọi micro-task nên <=4h.

| Task | US/Area | Work | Est. Dev h | Owner |
|---|---|---|---|---|
| P3-01 | US02 | Logout POST + antiforgery + web tests | 2.0 | Dev |
| P3-02 | US08 | Published-only catalog query + UI | 3.0 | Dev |
| P3-03 | US08 | Draft direct URL / no-key leak tests | 2.0 | Dev |
| P3-04 | US09 | Attempt/Answer mappings + status trigger | 3.0 | Dev |
| P3-05 | US09 | StartAttempt use case / owner checks | 3.0 | Dev |
| P3-06 | US09 | Student Take form / Submit flow | 3.0 | Dev |
| P3-07 | US09 | Atomic answers + Submitted transaction tests | 3.0 | Dev |
| P3-08 | Seam | Submitted payload S3->S4 contract test | 2.0 | Dev |
| P3-09 | Buffer | Reserve for seam/rework | 3.0 | Dev |

**Dev planned breakdown:** 21.0 h build/test + 3.0 h buffer = **24.0 h** (cap: 24h).

## 4. Test / verification sequence
1. Create clean SQLite test fixture with migrations and foreign_keys=ON.
2. Run Domain/Application unit tests touching sprint US.
3. Run SQLite integration covering relevant Q assertions and any new proposed negative test.
4. Run actual Razor HTTP integration for role/cookie/antiforgery/ownership where applicable.
5. Demo implemented screens and capture test command output/PR/CI run.
6. PO reviews each US AC; do not mark Done until complete.

## 5. Blockers / risk handling
R-03 S3/S4 Submit grading mismatch, student answer key leak, duplicate submits. Follow WA-2: same-day Yellow Flag when task overrun >20% or blocked >4 working hours; regular Tue/Fri RAG updates.

## 6. Sprint review template (fill only after execution)
| US | Demo URL/screen | Tests/CI | PR/commit | PO Accept/Fix | Status |
|---|---|---|---|---|---|
| US02 | PENDING | NOT RUN | PENDING | PENDING | Todo |
| US08 | PENDING | NOT RUN | PENDING | PENDING | Todo |
| US09 | PENDING | NOT RUN | PENDING | PENDING | Todo |
