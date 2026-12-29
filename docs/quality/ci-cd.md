# Git / Pull Requests / CI-CD Strategy

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Source status
Original report Figure 10 describes a **proposed** six-stage CI pipeline, not evidence that GitHub Actions already runs. This doc is a **target design** for Online Quiz solution.

## 2. Branching / review
- `main` protected; per-story `feature/US01-login`, `feature/US03-rbac`, etc.
- Commit subject examples: `feat(US04): validate and persist draft quiz`, `test(US03): reject student direct post`.
- PR title `[US04][S1] Create Draft Quiz` with AC list, Q/WEB tests, migration note and screenshots.
- One US may need multiple commits and optionally multiple PRs; each PR can contain multiple commits. Do not confuse User Story with PR or commit.
- Do not merge on red CI; do not waive failing flaky tests without repair. Require review and PO acceptance appropriate to demo milestone.

## 3. Proposed 6 gates
| Gate | Check | Fail policy |
|---|---|---|
| CI-01 Restore/format | dotnet restore, format verification | Block merge |
| CI-02 Compile | dotnet build Release | Block merge |
| CI-03 Domain/Application unit | dotnet test targeted unit suites | Block merge |
| CI-04 SQLite integration | Temp real SQLite, migrations, Q/trigger checks | Block merge |
| CI-05 Security + regression | HTTP integration; R01/R03/R04; US10 from S4 | Block merge |
| CI-06 Browser/PO/AI evidence | Playwright where implemented, PO UAT checklist, AI review | DoD/approval gate |

## 4. Example pipeline flow (design only)
```mermaid
flowchart LR
  PR[Pull Request] --> Restore[Restore + Format]
  Restore --> Build[Build]
  Build --> Unit[Unit Tests]
  Unit --> Sqlite[SQLite Integration]
  Sqlite --> Web[Web Security & Smoke]
  Web --> UAT[Browser/PO + AI Verification]
  UAT --> Merge[Merge to protected main]
```
PO UAT may be a manual protected branch gate rather than a GitHub job; don't claim it is automated unless configured.

## 5. PR artifact / Git traceability
For each US log: Story ID, Sprint, branch, PR number/URL, commit SHA(s), review approvals, CI run URL, tests list, screenshots, UAT decision. A PR is **not** a User Story; a commit is **not** a PR. Record real values only.

## 6. Deployment
The report presents a future six-step runbook: predeploy freeze → SQLite hot backup → apply idempotent migrations/publish app → smoke checks → rollback if failed → signoff. See `operations/deployment-runbook.md`. No deployment success is asserted.
