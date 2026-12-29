# Test Strategy & Test Levels

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Test purpose & reality
**Verified in source report:** SQLite 3.55.0 26/26 deterministic assertions (Q01–Q26) + backup/restore parity. **Not yet evidenced by report:** ASP.NET Core Razor end-to-end, EF migrations, live cookie+HTTP 403, Playwright browser tests, GitHub Actions pipeline. These are required for app implementation and must be marked pending until run.

## 2. Pyramid / priorities
| Level | Scope | Tools/approach | Exit |
|---|---|---|---|
| L1 Domain Unit | Quiz/Attempt transitions, title rule, grade arithmetic | xUnit + pure C# | 100% relevant AC assertions pass |
| L2 Application Unit | UseCase behavior, role+owner, validation/transactions | xUnit + in-memory fakes or mocks for ports | state/security/error paths pass |
| L3 SQLite integration | EF Core model, FK, partial index, triggers/view and parity | xUnit + isolated real temporary SQLite | Q-compatible tests + migration smoke pass |
| L4 Web integration | Razor GET/POST, cookie, antiforgery, actual HTTP 403/redirect | WebApplicationFactory + SQLite test DB | R01/R03/R04 true on web |
| L5 Browser / PO UAT | Four-screen workflow, responsive, key hidden, accessibility | Playwright + PO checklist | PO accepts actual UI |
| L6 Backup/deploy | Migrations, online backup restore, rollback | Operational smoke + parity counts | 0 unexpected data loss |

## 3. Test environment isolation
- Temp SQLite database **per test case**; apply migrations and actual triggers; foreign_keys=ON each connection.
- Use seeded teacher1, student1, student2 with deterministic fixture but secure test-only password handling.
- Protect production DB from test fixture/cleanup scripts. No shared mutable DB across parallel tests.
- Assertions must verify DB state after unauthorized request = 0 writes.
- Avoid treating EF InMemory as SQLite equivalence; it does not execute real SQL indexes/triggers.
- Compare grade output to independent raw SQL ground truth on 4/5,5/5,3/5, plus boundaries and non-divisible percentages.

## 4. Test data and negative cases
| Area | Positive | Negative |
|---|---|---|
| Auth | Teacher and Student login | bad password, wrong role, expired/tampered cookie |
| Draft | normal title, Q accepted, reload | blank title, Student direct POST |
| Questions | four choices, one key | duplicate key, invalid labels, mismatch question |
| Publish | complete Quiz | 0Q, incomplete Q, edited Published |
| Submit | 5 answer atomic submit | Draft Attempt, mismatched Choice, double submit |
| Grade | 80/100/60 results | skip state, regrade, SQL race |
| History/review | student own results, teacher own quiz | IDOR, other teacher/other student |
| Backup | 57,344 byte sample from report only | restore parity mismatch must fail gate |

## 5. Regression suite
`R01` sign in and routing; `R03` Student denied Teacher POST; `R04` Draft survives reload; US10 4/5=80% upon S4. Must run after each feature branch merge once web exists.

## 6. Evidence policy
A passing report JSON log is **legacy baseline evidence**, not CI evidence for new source. Attach real commands, output, environment, PR URL, commit SHA, Web screenshots/trace and date to QA report. Never write `PASSED` for tests not actually run.
