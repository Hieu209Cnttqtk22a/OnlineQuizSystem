# Deployment, Backup, Rollback & Release Handover

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Scope & status
The report contains a **planned** 6-step deployment/rollback runbook. This document is an executable checklist design, **not** evidence that production hosting, release or CI has already occurred. Local demo on HTTPS is the first step; public hosting requires additional environment hardening.

## 2. Six steps from source report (Section 7.3)
| Step | Action | Verification / gate |
|---|---|---|
| 1 Pre-deploy freeze | Require green 6-stage CI, tag v1.0-mvp on real commit | 0 failed gates, PO signoff |
| 2 Hot backup | SQLite Online Backup API snapshot and SHA-256 hash | Backup readable and hash logged |
| 3 Deploy/migrate | Publish Razor Pages binary and idempotent EF SQLite migrations | No errors; PRAGMA foreign_keys=ON |
| 4 Smoke | R01 Login, R03 403, R04 Draft persistence, US10 4/5=80% | 100% applicable smoke pass |
| 5 Rollback | Stop traffic, restore snapshot if any smoke/schema error | Verify row parity / selected business queries |
| 6 Handover | Archive checksums, logs, PR/CI evidence and signoff | Recorded release approval |

## 3. Database backup correctness
- Use SQLite Online Backup API or safe controlled VACUUM INTO strategy; do not naively copy a DB while WAL writes continue.
- Record snapshot path, SHA-256, row counts and time, SQLite version, PR/commit.
- Source report measured 57,344B snapshot, 0.56ms backup, 0.62ms restore (single-run local); retest after hosting. Avoid using those times as guaranteed SLA.

## 4. Migration + rollback caution
SQLite data migrations can be forward-only. Restoring an old snapshot will **discard writes made after backup**; preserve failed-state copy for reconciliation when users have begun taking quizzes. The target rollback time <60s is not validated by the tiny local restore sample. If a new release introduces schema changes, rehearse full app+DB rollback before launch.

## 5. Smoke / health / security
- HTTPS enforced and secure cookies configured. DataProtection keys persisted; avoid cookie invalidation on each restart.
- Ensure database permissions are least privilege, backups protected and not publicly served.
- Run actual HTTP role/ownership, antiforgery and key-hiding tests.
- Inspect Published and Graded immutability directly against deployed SQLite.

## 6. Release checklist
- [ ] Actual source code builds (not just docs)
- [ ] US01–12 AC evidence and PO UAT accepted
- [ ] All Q-compatible SQLite integration tests passed
- [ ] Browser/HTTP regression tests passed
- [ ] Backup/restore checksum and row parity verified
- [ ] Migrations rehearsed and rollback documented
- [ ] Release tag/CI evidence archived
- [ ] No default seed passwords exposed publicly
