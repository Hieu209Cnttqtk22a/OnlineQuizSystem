# System Architecture — Clean Architecture + SOLID + Razor Pages

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Architectural context
Modular **ASP.NET Core Razor Pages Monolith**. Không microservices, không client SPA, không REST API riêng, không JWT. Dùng Cookie Authentication, EF Core, SQLite. Ba vòng **Core / Common Data / Feature** của báo cáo được ánh xạ thành 4 projects Clean Architecture nhưng không thay đổi business invariants.

## 2. Logical container
```mermaid
flowchart TD
 Browser[Browser: desktop/mobile] -->|HTTPS GET/POST, cookie, antiforgery| Web[OnlineQuiz.Web: Razor Pages + PageModels]
 Web -->|UseCase / Query interfaces| App[OnlineQuiz.Application]
 App --> Domain[OnlineQuiz.Domain]
 Infra[OnlineQuiz.Infrastructure: EF Core / SQLite] -->|implements ports| App
 Infra --> Domain
 Web -->|DI registration / composition root| Infra
 Infra --> SQLite[(SQLite database)]
```
**Dependency direction (project references):** `Application -> Domain`; `Infrastructure -> Application + Domain`; `Web -> Application + Infrastructure` (Web is composition root). Domain references none of Web/EF/SQLite. *Do not interpret diagram arrows as runtime call-direction only.*

## 3. Project structure (target, not existing implementation)
```text
OnlineQuizSystem.sln
src/
  OnlineQuiz.Domain/Entities, Enums, Rules, Exceptions
  OnlineQuiz.Application/Features/{Authentication,Quizzes,Attempts,Results}, Abstractions, DTOs
  OnlineQuiz.Infrastructure/Persistence/{QuizDbContext,Configurations,Repositories,Migrations,Sql}, Authentication, Seed
  OnlineQuiz.Web/Pages/{Account,Teacher,Student,Shared}, wwwroot, Program.cs
tests/
  OnlineQuiz.Domain.Tests/
  OnlineQuiz.Application.Tests/
  OnlineQuiz.Integration.Tests/
  OnlineQuiz.E2E.Tests/
```
Không tạo một interface CRUD tổng quát khổng lồ. Chỉ tạo contract cho hành vi cần implement; có thể gộp abstraction nếu hành vi thật sự đồng nhất.

## 4. SRP / OCP / LSP / ISP / DIP
| SOLID | Implementation rule | Anti-pattern |
|---|---|---|
| SRP | Một UseCase giải quyết một thao tác; PageModel chỉ bind/authorize/dispatch/render | Tính điểm trong PageModel |
| OCP | Bổ sung query handler/policy qua interface phù hợp; không sửa lõi grading chỉ vì thêm report format | Thêm switch-case feature không liên quan vào QuizService |
| LSP | Repositories/adapters tuân thủ cùng hợp đồng lỗi, transaction và cancellation | Mock repository bỏ qua rules khác production |
| ISP | IUserReader, IQuizWriter, IAttemptReader chỉ expose đúng nhu cầu | IGenericRepository<TEntity> chứa mọi method CRUD |
| DIP | Application phụ thuộc abstractions; Infrastructure implement | Application new QuizDbContext/HttpContext |

## 5. Server request path
```text
HTTPS request
 -> Authentication middleware (cookie unprotect, principal)
 -> Authorization (Teacher/Student policy)
 -> Antiforgery on unsafe Razor form requests
 -> Razor PageModel OnGet/OnPost handlers
 -> Application UseCase/Query (identity + ownership + business validation)
 -> Infrastructure Repository / EF Core transaction
 -> SQLite CHECK/FK/UNIQUE/triggers/view
 -> Redirect after POST (PRG) or render validation
```
`[Authorize]` protects Razor Page class/folder; Razor handlers have no per-handler `[Authorize]` semantics. Separate pages if policy differs. Anti-forgery is not optional because cookies are browser-sent automatically.

## 6. Bounded functional modules
| Feature group | Use cases | Primary methods |
|---|---|---|
| Authentication | US01–03 | SignIn, SignOut, role authorization, current user |
| Quiz Authoring | US04–07 | CreateDraft, AddQuestion, EditDraftQuestion, Publish |
| Student Taking | US08–09 | BrowsePublished, StartAttempt, Submit |
| Grading & Reporting | US10–12 | Grade, GetStudentHistory, GetTeacherResults |

## 7. Functional boundary + handoff
**US09 Submit** ends at `Submitted` in S3; **US10 Grade** begins at `Submitted` in S4. The final web workflow may invoke both sequentially, but persistence transitions must remain two-step and atomic at each boundary, with failure/retry policy for a Submitted attempt that has not yet been graded.

**US05 Add Question** can offer Teacher/Edit page in S2. **US06 Edit Existing Question** remains S5, despite folder reuse.

## 8. Authentication module specifics
- `User` domain role is `Teacher` or `Student` only.
- Password hash verified server-side (salted modern password hasher); don't store plaintext or fabricate deterministic hashes in test production.
- Cookie configured HttpOnly, Secure on HTTPS, SameSite policy, explicit expiry; ASP.NET Core DataProtection keys persisted outside process for production.
- Role claims are not ownership checks: require `quiz.teacher_id==CurrentUser.Id` / `attempt.student_id==CurrentUser.Id` before reads or writes.
- Signout under `/Account/Logout` POST, anti-forgery enabled. JWT/refresh token/API controllers not part of scope.

## 9. Cross-cutting implementation principles
- Validate inbound fields with explicit input models; no mass assignment of EF entities from forms.
- Use `CancellationToken` for async database operations; no async void.
- Typed domain/application errors: NotFound, Forbidden, Validation, Conflict/StateInvalid, PersistenceFailure; translate to user-facing error/403/404 without leaking stack traces.
- Use PRG after successful POST; ensure duplicate/double submissions do not create duplicate Attempts or regrade.
- SQLite foreign_keys ON; fail closed if required triggers missing; migration smoke on startup/deploy.
- Structured logging with request correlation; log technical IDs but not passwords/cookies/answer-key details for students.
- Transactions for add question, edit key, publish, submit and grade.
- UI shows deterministic statuses Draft/Published/In Progress/Submitted/Graded.

## 10. Branch / CI architecture
`feature/USxx-short-name` -> PR -> code review/test evidence -> protected main. Six gates planned: restore/build; Domain unit tests; SQLite integration; authorization/negative tests; regression smoke (R01,R03,R04,US10); PO UAT/AI verification. Do not call a gate Done if only report Python suite passed.

## 11. Architecture testing
- Domain assembly must not reference Infrastructure, Web, EF Core, Microsoft.AspNetCore.
- Application must not reference Web or SQLite packages; no `DbContext` or `HttpContext` in Use Cases.
- EF Core SQLite integration tests use isolated temp DB, migrations and triggers applied.
- Web integration tests assert actual HTTP redirect/cookie/403 + 0 DB writes.
- Browser E2E verifies 4-screen workflow after implemented.

## 12. ADR governance
See `adr/index.md` (ADR-01 monolith; ADR-02 SQLite; ADR-03 cookie RBAC; ADR-04 Published lock; ADR-05 horizontal slicing/seam). Any move from .NET 8 -> .NET 10 or addition of API/JWT requires a formal technical decision, not a silent implementation change.
