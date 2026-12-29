# Definition of Done — SCR-05 14 Criteria & D1–D7

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. DoD gates
The source report maps Session 9 gates **D1–D7** to 14 SCR-05 items. Its SQLite assessment reports several `Met` based on the relational harness; web implementation must prove each applicable gate again. Do not inherit original Q01–Q26 as a current CI pass.

| # | Criterion | Gate/Source | App evidence required |
|---|---|---|---|
| 1 | All AC met end-to-end | D1 | Razor UI + service + DB real tests |
| 2 | Build/compile clean | D2 | dotnet build 0 errors |
| 3 | Unit tests pass | D3 | xUnit summary for changed feature |
| 4 | SQLite integration passes | D4 | SQLite temp DB, migrations, triggers |
| 5 | RBAC/auth bypass negative tests | D5 | 403 + 0 writes on real HTTP |
| 6 | Edge-case validation | D3/D4 | Q/blank/title, 4 choices, 1 key |
| 7 | Published/Graded state locks | D4 | mutation and transition tests |
| 8 | Regression smoke | D6 | R01,R03,R04, US10 after S4 |
| 9 | Layering/naming consistency | D2/WA-3 | architecture test + review |
| 10 | Peer review with evidence | WA-3 | reviewer signoff + AC links |
| 11 | Backup/restore zero loss | NFR-04 | fresh benchmark & row parity |
| 12 | Traceability updated | SCR-13/14 | backlog, test, RAID, PR |
| 13 | PO Level 3 UAT accepts increment | D7 | actual web walkthrough & PO decision |
| 14 | AI-assisted content/code independently verified | AI Gate | test / review of generated change |

## 2. Definition of Ready
- US id, actor, scenario, preconditions and AC locked.
- Dependencies completed or explicit stub/seam defined.
- Test data fixtures + negative cases understood.
- PO resolves unclear AC within 48h (WA-4).
- Estimated work broken into <=4h tasks (WA-2).

## 3. PR-level completion checklist
- [ ] Story scope matches assigned Sprint and approved AC
- [ ] Razor PageModel contains no business/persistence logic
- [ ] Server role + ownership/antiforgery secure
- [ ] DB migrations preserve all constraints/triggers/view
- [ ] Unit/integration/web tests pass locally
- [ ] Clean architecture dependency tests pass
- [ ] CI green with trace/logs
- [ ] No leaked answer keys/cookies/passwords
- [ ] Screenshots/UAT notes linked
- [ ] PO accepts increment / documented reviewer

## 4. Status taxonomy
- `Todo`: not started.
- `Doing`: implementation in progress.
- `In Review`: PR open, AC/test evidence incomplete or awaiting review.
- `Blocked`: dependency, failing gate, missing approved AC.
- `Done`: full 14-point applicable DoD, PO acceptance, merge gate met.

**Important:** Sprint 1 Review is marked **Pending Review** in original report; this documentation does not convert it to Done.
