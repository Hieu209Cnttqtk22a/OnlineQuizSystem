# Backlog-to-Code Map — 12 US / 4 UC / 5 Sprint

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Precise placement
| US | Domain / Application | Infrastructure | Razor Web | Tests |
|---|---|---|---|---|
| US01 | SignInUseCase, IUserReader, IPasswordVerifier | EfUserReader, password hasher | Account/Login | Q01–Q03, WEB-01/02 |
| US02 | SignOut workflow | Cookie scheme config | Account/Logout | WEB-12 |
| US03 | ICurrentUser, authorizer/owner guard | DB role trigger, scoped reads | Authorize Teacher/Student folders | Q03/Q04, WEB-03..07 |
| US04 | Quiz.CreateDraft, CreateDraftQuizUseCase | Quizzes mapping/CHECK | Teacher/Quizzes/Create | Q05–Q09, WEB-14 |
| US05 | Question/Choice, AddQuestionUseCase | Question/Choice mappings/index | Teacher/Edit add handler | Q11–Q12 |
| US06 | EditDraftQuestionUseCase | update + correct-key transaction + lock | Teacher/Edit edit handler | Q13,Q18–Q20,WEB-10 |
| US07 | Quiz.Publish policy, PublishQuizUseCase | publish trigger + lock | Teacher/Publish | Q10,Q14,Q16,Q20 |
| US08 | BrowsePublishedQuizzesQuery | status=Published projection | Student/Quizzes | Q15,Q17,WEB-08 |
| US09 | StartAttempt/SubmitAttempt UseCases | Attempt/Answer mappings + transaction | Student/Take | Q21–Q22,WEB-09/15 |
| US10 | GradeAttemptUseCase + grading policy | conditional update scores/status | Submit-to-grade orchestration | Q23–Q24 |
| US11 | GetStudentHistoryQuery | v_attempt_summary filtered by Student | Student/History | Q25,WEB-07 |
| US12 | GetTeacherResultsQuery | v_attempt_summary filtered by Teacher | Teacher/Results | Q26,WEB-13 |


## 2. Responsibility split
- Commands mutate only in Application Use Case; queries are read-only; no need CQRS framework or mediator bus.
- ORM entities can be mapped from Domain without forcing Domain to reference EF.
- Repository ports by aggregate/service responsibility; no need generic `IRepository<T>` for all six tables.
- Service tests can use fakes; SQLite tests must apply triggers/index/view.

## 3. Sprint sequencing contracts
- S1 can compile foundation without Questions/Attempts/Results business UI, but migration plan should preserve future six-table target.
- S2 creates published data for S3; S5 Edit rule does not weaken Published lock established S2.
- S3 seam tests `Submitted` schema and Answers semantics; S4 can grade it without schema incompatible rewrite.
- S5 shared summary view serves Teacher while S4 already used it for Student.

## 4. Code review red flags
- `new QuizDbContext()` inside PageModel or Application
- Using JWT/Swagger/Controller/MapPost as default when Razor is sufficient
- Trusting `teacherId`/`studentId`/`scorePct` posted from form
- Returning `is_correct` to Student DTOs
- Allowing Published edits because UI button hidden
- `OnGet` causing database mutation
- Skipping real SQLite because EF InMemory passed
- Moving US02 into S1 or US06 into S2 without plan update
- Calling legacy 26/26 SQLite proof of 12 web US completion
