# Razor Page Route / Handler Contracts (No REST API)

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Binding rules
Routes come from report Table 3.3, with a few implementation-friendly page-path refinements. HTTP GET retrieves pages; POST submits forms. These are **Razor handlers**, not JSON REST endpoints. Authorization is page/folder level, not per handler attribute.

| Route | Verb | Role | US | Contract |
|---|---|---|---|---|
| /Account/Login | GET/POST | Anonymous | US01 | Verify hash, sign in cookie, role redirect |
| /Account/Logout | POST | Authenticated | US02 | Sign out cookie + redirect Login |
| /Teacher/Quizzes | GET | Teacher | US03/04 | Own Draft/Published quizzes list |
| /Teacher/Quizzes/Create | GET/POST | Teacher | US04 | Title trim >=1, create Draft, PRG |
| /Teacher/Edit/{id} | GET/POST | Teacher | US05/06 | Add/edit A–D, Draft-only, owner |
| /Teacher/Publish/{id} | POST | Teacher | US07 | Publish gate, status lock |
| /Student/Quizzes | GET | Student | US08 | Published-only catalog, no key field |
| /Student/Take/{id} | GET/POST | Student | US09/10 | Start/Submit, then Grade from S4 |
| /Student/History | GET | Student | US11 | Own Graded attempts newest first |
| /Teacher/Results/{id} | GET | Teacher | US12 | Own quiz, all class Graded attempts |


## 2. OnGet / OnPost rules
- Use `OnGet` for view data; `OnPost` for mutations. `OnPostPublishAsync` named handlers only when shared page policy is identical; otherwise separate page.
- Bind explicit request input objects to prevent mass assignment; IDs in URL are looked up and owner-scoped.
- Use antiforgery token. PRG after successful writes avoids accidental resubmit on refresh.
- Return 403 for authenticated wrong role; DB check remains final guard. Anonymous is challenged.
- Allow `CancellationToken` and async DB methods; never perform expensive SQL rendering in Razor view.

## 3. Student input-output separation
**Student Take VM** may include Quiz title, question number/stem, Choice id/label/text. Must **not** include `is_correct`, correct_key or score from browser. Score view only after server grade, subject to owner.

## 4. Server flow examples
```text
POST /Teacher/Quizzes/Create
  -> role guard Teacher
  -> anti-forgery
  -> CreateDraftQuizUseCase(current Teacher, trimmed title)
  -> SQLite CHECK+teacher trigger
  -> 302 /Teacher/Edit/{quizId}

POST /Student/Take/{quizId}
  -> role guard Student + anti-forgery
  -> SubmitAttemptUseCase(current Student, attempts and selected Choice IDs)
  -> transaction insert Answers and status Submitted
  -> (S4) GradeAttemptUseCase on Submitted Attempt
  -> 302 /Student/Result/{attemptId} [proposed result route]
```

## 5. Account and error considerations
- Login page should not disclose user existence.
- AccessDenied page should show generic role-denied message.
- Edge-case title: `Q` accepted, `  ` rejected; error includes no SQL text.
- Field-specific validation for four choices and answer key; publish-error summary lists questions requiring correction.
