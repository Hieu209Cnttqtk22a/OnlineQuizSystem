# AGENTS.md — Implementation Guide for AI Coding Agents

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Project identity
Online Quiz System — Group 07, ICTU Software Project Management final project. **This repository package is DOCUMENTATION ONLY**; do not assume the real Online Quiz source tree or CI is present. Reference report and sample demo are not application code to overwrite. This file exists to guide Antigravity, Command Code, OpenCode, Qoder and similar agents in a future implementation repository.

## 2. Non-negotiable scope
- 4 official UC: UC1 login/out+roles, UC2 Teacher author/edit/publish, UC3 Student browse/submit, UC4 grading/results.
- 12 US, 5 Sprints, 3 Releases, 48.0 PPS; original sprint mapping must not be altered.
- Razor Pages + Cookie Authentication + EF Core + SQLite; **NO standalone REST API, Swagger, JWT, MAUI, Admin, AI generation, webcam, payments, LMS sync, microservices**.
- Report .NET 8/EF Core 8 is baseline. Propose .NET 10 separately; do not silently change.
- Published content/answer key immutable, Graded attempts immutable, one-way state transitions.
- No answer key/is_correct in Student ViewModels, markup, logs or sent data.

## 3. Read first — deterministic context map
| Task type | Read in order |
|---|---|
| Any new US | docs/prd.md -> docs/user-stories.md -> docs/business-analysis.md |
| Business flow | docs/use-cases.md -> docs/quality/traceability-matrix.md |
| Database | docs/erd.md -> docs/adr/ -> docs/quality/test-cases.md |
| Razor UI | docs/ui-ux-spec.md -> docs/implementation/handler-contracts.md |
| Architecture | docs/system-architecture.md -> docs/implementation/design-patterns.md |
| Auth/security | docs/auth-security.md -> ADR-003 -> test-cases |
| Sprint work | docs/sprints/sprint-XX.md -> quality/definition-of-done.md |
| Risk/open ambiguity | docs/decisions-required.md -> governance/risk-change-decision-log.md |


## 4. Required project boundaries
- Domain references **nothing** in Web/Infrastructure/EF/ASP.NET Core.
- Application references Domain only; contains Use Cases / queries / DTOs / outbound abstractions.
- Infrastructure contains EF Core, SQLite, migrations, repository adapters, seed and DB triggers/view.
- Web Razor Pages contains PageModels, input binding, antiforgery, cookie auth, authorization and rendering; invokes Application, not business SQL.
- Repositories enforce persistence, not UI logic; no `DbContext` in PageModels.
- Use cases must check authenticated user and owner for all resource-specific access.

## 5. Safe work cycle per User Story
1. Read that US's Sprint, UC, AC, BR, DB schema and test IDs.
2. Implement minimal vertical feature inside correct layers; avoid future-Sprint features.
3. Write negative tests before claiming security/state correctness.
4. Run `dotnet restore`, `dotnet build`, `dotnet test` as applicable; real SQLite integration not EF InMemory.
5. Verify unchanged Q-compatible constraints (published lock, one-way attempt, title trim, single key).
6. Run Web HTTP integration for 403/ownership/anti-forgery and browser E2E if built.
7. Show actual test commands/summary, changed files, PR/commit if existing, open decisions and limitations.
8. Never mark Done until user/PO acceptance and DoD #1–14 applicable items are confirmed.

## 6. Source of truth and conflict resolution
1. User instruction and approved PO/CR > report business baseline > accepted ADR and BR > code already merged > proposed docs > demo source.
2. If implementing a choice not in report (e.g. unanswered answers, multiple concurrent attempts, .NET version), record pending decision and prefer minimal nonbreaking behavior.
3. If an apparently useful change breaks an accepted baseline, **do not implement silently**. State the conflict and propose CR/ADR.

## 7. Branching / change hygiene
- Branch `feature/USxx-short-topic`, commit `feat(USxx): ...`, PR `[USxx][Sx] ...`.
- Never reset/rebase/force-push or modify unrelated repositories or sample zip.
- Every PR includes AC, BR references, new tests, migrations, expected DB transitions, screenshots, actual CI and PO signoff state.
- Do not create fake PR URLs, hashes, CI badges, release dates or test PASS logs.

## 8. Special gotchas
- US02 logout belongs S3 **not S1**, though shared Login page can be prepared earlier.
- US06 complete Draft editing belongs S5 **not S2**, though question addition belongs S2.
- US07 Publish requires **>=1** complete Question, not exactly 5; 5Q is the G1 demonstration dataset.
- Q04 demonstrates DB denial, not actual HTTP 403. Write real Web integration test.
- Partial unique index ensures **at most 1** correct key. Publish gate enforces **exactly 1**.
- Python/SQLite 26/26 historical tests are **not** web app DoD/CI.

## 9. Completion report format
```text
US/Sprint/UC:
Changed source files:
Behavior implemented (AC IDs):
Tests run (exact commands + actual results):
DB migrations/index/triggers impact:
Security (role + owner + CSRF):
Architecture boundary verification:
PR/Commit/CI links (only real):
Unresolved decisions/known limits:
PO acceptance status:
```
