# Agent Guardrails — Clean/SOLID Razor Pages Safety Rules

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Non-negotiable project safety
- Never modify `RoomToRentRadar-dev2.zip` or borrow MAUI/JWT/API modules. This is a different business product.
- Scope change requires PO CR. Implement current Sprint only. Files outside explicit task scope require explanation first.
- No claim of runtime verification without actually executing tests. Never invent CI/PR evidence.
- Maintain buildability before/after each change; use incremental commits and no destructive commands.

## 2. Architecture and SOLID
- Domain plain C#: no EF, ASP.NET Core, HttpContext, PageModel, Razor, SQLite packages.
- Application mediates all operations; depends on abstractions not concrete EF repositories. No circular projects.
- Web PageModel is thin; uses `[Authorize]` at PageModel/folder level; no business calculations/SQL in handlers.
- Infrastructure implements outbound interfaces, EF migrations and SQLite schema.
- Avoid speculative generic repositories/mediator/message bus. Use only abstractions needed by current US.
- SRP one responsibility; ISP narrow ports; DIP application dependencies inward; OCP only where change is demonstrated; LSP keep behavior contracts.

## 3. Identity and security
- Use Cookie Auth, not JWT. POST mutation requires antiforgery. GET should never mutate.
- Never trust posted user IDs, role, correct answer or score. Resolve identity from Claims.
- Role check PLUS resource owner check. Student must not see correct keys or other students' data.
- Strictly validate posted Question/Choice/Attempt cross-entity IDs. Protect against IDOR and mass assignment.
- Do not log plaintext passwords, cookies, answer keys, private results.

## 4. Database and transaction
- SQLite foreign_keys ON; enforce CHECK/UNIQUE and partial correct-key index.
- Assert `Quiz Draft -> Published` one-way; blocks Published stem/choice/key changes and unpublish.
- Assert `Attempt In Progress -> Submitted -> Graded` one-way; preserve graded score integrity.
- Atomically save 4 choices, key changes, submit answers, grade results.
- EF Core migration must preserve all verified invariants; tests run against actual SQLite.
- No schema edits solely to pass one test while violating report's six-table contract.

## 5. Concurrency + idempotency
- Avoid double-click double Submit, duplicate Attempt creation, concurrent Grade and Edit/Publish race.
- Conditional updates / unique constraints / transactions must fail closed and leave DB consistent.
- On failure, distinguish user validation, forbidden, invalid state, DB transient errors without sensitive leak.
- CancellationToken through async methods; no swallowed exceptions, no empty catch blocks.

## 6. DoD and quality
- Tests: Domain, Application, SQLite, Web auth/CSRF, regressions, UAT.
- `dotnet build` and tests pass with actual logs; no skipped failing gate as workaround.
- Sprint status updated only after actual implementation and PO review.
- Keep Q01–Q26 independent test mapping and check tests for new hardening invariants.

## 7. Stop/clarify triggers
Do not invent a policy for unanswered questions, attempts limit, user registration, title editing, delete flows, .NET upgrade, grading retry. Record `docs/decisions-required.md` issue. If user clearly authorizes a decision in future, update policy/BR/AC before code; in other situations choose minimal no-new-feature action.

## 8. Post-flight checklist
- [ ] Only intended project/path files changed
- [ ] No API/JWT/Admin/mobile/external services introduced
- [ ] Correct Sprint and US IDs and AC links
- [ ] Domain/Application dependency test passes
- [ ] SQLite schema/triggers/index preserved
- [ ] Role/ownership/antiforgery verified
- [ ] No answer key exposed to Student
- [ ] Unit/integration/HTTP smoke executed
- [ ] PR/commit/CI and PO status reported honestly
- [ ] Docs and traceability updated
