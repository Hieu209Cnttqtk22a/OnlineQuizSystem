# Master Test Cases — Q01 to Q26 + Web Extensions

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Historical SQL verification Q01–Q26
The following assertions were **reported** as 26/26 PASS on SQLite 3.55.0 in Appendix C. This table is the expected behavior checklist for C# reimplementation; no new test has been executed by this documentation package.

| ID | US | Assertion | Expected observed |
|---|---|---|---|
| Q01 | US01 | Seed Teacher/Student accounts | 3 users: teacher1 Teacher, student1 Student, student2 Student |
| Q02 | US01 | Duplicate username blocked | UNIQUE username fails |
| Q03 | US03 | Admin role rejected | CHECK role Teacher/Student |
| Q04 | US03 | Student cannot create quiz | AUTHZ_DENIED, 0 quiz writes |
| Q05 | US04 | Teacher creates Draft title | Week 1 Math Quiz, Draft |
| Q06 | US04 | Single-char title accepted | Q, Draft |
| Q07 | US04 | Whitespace title rejected | TRIM CHECK fails |
| Q08 | US04 | Empty title rejected | TRIM CHECK fails |
| Q09 | US04 | Fresh SQLite connection reload | Draft still persists |
| Q10 | US07 | 0-question publish blocked | PUBLISH_INVALID |
| Q11 | US05 | 5 MCQ x 4 choices + 1 key | 5 Q, 20 choices, 5 keys |
| Q12 | US05 | Second correct key blocked | partial UNIQUE fails |
| Q13 | US06 | Edit Draft question stem | revised stem persists |
| Q14 | US07 | Publish <4 choices blocked | PUBLISH_INVALID |
| Q15 | US08/09 | Draft cannot be attempted | STATE_INVALID |
| Q16 | US07 | Valid Quiz published | status Published |
| Q17 | US08 | Published-only browse | Draft hidden |
| Q18 | US06 | Edit Published stem blocked | LOCK_VIOLATION |
| Q19 | US06/07 | Edit Published key blocked | LOCK_VIOLATION |
| Q20 | US07 | Revert Published to Draft blocked | LOCK_VIOLATION |
| Q21 | US09/10 | Attempt skip In Progress->Graded blocked | STATE_INVALID |
| Q22 | US09 | Submit five answers | 5 Answers, status Submitted |
| Q23 | US10 | Grade 4/5 | 80.0%, status Graded |
| Q24 | US10 | Graded->Submitted blocked | STATE_INVALID |
| Q25 | US11 | Student history | Attempt 2 100%, Attempt 1 80% |
| Q26 | US12 | Teacher results | student1 80%/100%; student2 60% |

## 2. Course test-case mapping
| ID / family | Scope | Expected |
|---|---|---|
| R01 | US01 sign-in routing | Correct role dashboard and credential handling |
| R03 / TC04-05 | US03 + US04 denied Student POST | HTTP 403 and 0 DB writes |
| R04 / TC04-04 | US04 Draft persistence | Reload/fresh DB connection sees Draft |
| TC04-01 | Create ordinary Draft title | Week 1 Math Quiz persisted |
| TC04-02 | Create 1-char title | Q accepted |
| TC04-03 | Whitespace-only title | Rejected |
| TC05-01..02 | US05 MCQ key | 5x4 choices with one key, duplicate key rejected |
| TC07-01..04 | US07 publish/lock | invalid denied; valid published; mutation denied |
| TC08-01..02 | US08/09 published-only | Draft hidden and unattemptable |
| TC10-01..04 | US09..12 grading/history/results | one-way state, 80%, history/class view |

## 3. Web integration/security cases (proposed, must implement)
| ID | Given / When | Then |
|---|---|---|
| WEB-01 | valid Teacher submits login form | cookie + Teacher redirect + authorized Teacher GET |
| WEB-02 | valid Student submits login form | cookie + Student redirect |
| WEB-03 | Student auth cookie direct POST /Teacher/Quizzes/Create | 403 and unchanged quizzes count |
| WEB-04 | Anonymous GET protected page | challenge/redirect Login |
| WEB-05 | POST without anti-forgery | reject; 0 database writes |
| WEB-06 | Teacher 1 accesses Teacher 2 Quiz ID | deny; 0 sensitive response/write |
| WEB-07 | Student 1 accesses Student 2 Attempt ID | deny; 0 sensitive response |
| WEB-08 | Student opens Published quiz page HTML | no correct-key/is_correct leaks |
| WEB-09 | POST Submit twice or race | no duplicate answers/score transition |
| WEB-10 | Edit and Publish race | no post-Published question change |
| WEB-11 | Graded attempt update score or answer via route | reject; score stable |
| WEB-12 | Logout then GET /Student/History | challenge/redirect |
| WEB-13 | Teacher result query of Quiz B | deny or 404; no result leakage |
| WEB-14 | invalid form title Q/blank | Q works; blank validation + 0 writes |
| WEB-15 | S3 stub seam Submitted payload fed to S4 grader | compatible schema; 80% sample after S4 |

## 4. Test case mini-template
```text
Test ID / US / BR / Level / Setup / Given / When / Then
Expected HTTP / Expected DB delta / Teardown / Artifact location
Execution status (NOT_RUN | PASS | FAIL | BLOCKED)
Date UTC / Commit SHA / CI Run URL / Reviewer
```

## 5. Backups
Backup timing in source report: snapshot 57,344 bytes, ~0.56ms backup, ~0.62ms restore, 100% row parity across users(3), quizzes(2), questions(6), choices(23), attempts(3), answers(15). Treat these as single-machine measured evidence, not guaranteed production targets; rerun on deployed environment.
