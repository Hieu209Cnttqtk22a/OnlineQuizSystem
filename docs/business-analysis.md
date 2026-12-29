# Business Analysis & Stable Business Rules Catalog

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Business context / As-Is vs To-Be
**As-Is:** Teacher in/photocopy quizzes, manually mark answers and transcribe grades; feedback delayed; data integrity can drift if paper/spreadsheet keys change. Enterprise LMS creates overhead for short MCQ exercises.

**To-Be:** Teacher login -> Draft -> add 4-option MCQs -> Publish/Lock -> Student sees Published only -> starts/submits Attempt -> system auto-grades -> personal history/class review.

**Stakeholders:** Teacher & Student (system actors); PO owns business priority/AC/UAT; Lead Developer owns code/integrity/tests; Scrum Master owns Sprint/risks; instructor reviews academic evidence. These are not additional app roles.

## 2. Personas and permissions
| Persona | Primary jobs | Cannot |
|---|---|---|
| Teacher | Create/manage own Draft, publish, review own quiz results | Take Student-only quiz, edit Published, access other Teacher private draft |
| Student | Browse Published, take/submit, see own scores | Create/publish quiz, see Draft, see answer key, see other student history |
| Anonymous | Open login page only | Protected Teacher/Student workflows |

## 3. Domain language
| Term | Định nghĩa |
|---|---|
| Quiz | Bài kiểm tra có Teacher owner, title và Draft/Published status |
| Question | Câu hỏi MCQ trong Quiz, có thứ tự question_no và stem |
| Choice | Một trong bốn lựa chọn A–D, chứa choice_text và is_correct |
| Answer key | Choice có is_correct=1, đúng một key/Question trước Publish |
| Attempt | Một lần Student làm Quiz, status In Progress/Submitted/Graded |
| Answer | Choice mà Student chọn ở một Question trong Attempt |
| Graded | Attempt đã được tính và lưu correct/total/score_pct |
| Published lock | Bất biến nội dung quiz sau Publish, bảo vệ score reproducibility |
| Owner | teacher_id của Quiz hoặc student_id của Attempt |

## 4. Business Rules Catalog — stable IDs
Mã BR bên dưới là **mã quản trị tài liệu mới đề xuất**, không phải mã đã tồn tại trong báo cáo. Giữ nguyên ID trong PR/tests sau khi được nhóm chấp thuận; không renumber.

### 4.1 Authentication & authorization (BR-AUTH, BR-RBAC)
| ID | Rule | Authority |
|---|---|---|
| BR-AUTH-01 | Only Teacher and Student roles are valid in users.role | Report Q03 |
| BR-AUTH-02 | Login verifies hashed password, grants signed protected Cookie claim identity and role | Report UC1 / ADR-03 |
| BR-AUTH-03 | Invalid username/password gives generic failure and no auth session | Report US01 |
| BR-AUTH-04 | POST logout signs out cookie scheme and protected pages challenge afterward | Report US02 |
| BR-RBAC-01 | Every Teacher write/read route uses server-side role guard | Report US03 |
| BR-RBAC-02 | Every Student taking/history route uses server-side role guard | Report US03 |
| BR-RBAC-03 | Authorized role alone is not sufficient; verify resource owner (teacher_id/student_id) | Hardened technical rule inferred from owner model |
| BR-RBAC-04 | Student direct POST to Teacher create -> 403, zero DB writes | Report TC04-05 / Q04 |
| BR-RBAC-05 | Do not trust role/user/teacher/student IDs from posted form | Security implementation requirement |

### 4.2 Quiz authoring / publication (BR-QUIZ)
| ID | Rule | Authority |
|---|---|---|
| BR-QUIZ-01 | Quiz title trimmed length >=1; Q valid, blank invalid | Report D-05 / Q05–Q09 |
| BR-QUIZ-02 | New Quiz is Draft and belongs to authenticated Teacher | Report US04 |
| BR-QUIZ-03 | Question stem trimmed nonempty, question_no >=1 and unique per Quiz | Report Table 3.2 |
| BR-QUIZ-04 | Each publishable Question has Choice labels exactly A–D, 4 total | Report US05/US07 |
| BR-QUIZ-05 | Question has exactly 1 correct Choice at Publish; partial index ensures at most 1 | Report Q12 / Q14 |
| BR-QUIZ-06 | Quiz can Publish only with >=1 Question and each Question complete | Report Q10/Q14/Q16 |
| BR-QUIZ-07 | Published Quiz cannot update questions/choices/keys or unpublish | Report ADR-004 / Q18–Q20 |
| BR-QUIZ-08 | Draft editing permitted and Published editing denied in app and DB | Report US06/ADR-004 |
| BR-QUIZ-09 | 5 questions is G1 demo target; >=1 question is publish gate baseline | Reconciliation: report Table 1.1 vs US07 |

### 4.3 Student attempt & grading (BR-ATT, BR-GRADE)
| ID | Rule | Authority |
|---|---|---|
| BR-ATT-01 | Only Student account can create Attempt for Published Quiz | Report Q15/US09 |
| BR-ATT-02 | Attempt sequence In Progress -> Submitted -> Graded is one-way | Report Q21–Q24 |
| BR-ATT-03 | Exactly at most one selected Choice per Question in an Attempt | Report answers UNIQUE(attempt_id,question_id) |
| BR-ATT-04 | Submit persists Answers + status transactionally | Report US09 |
| BR-ATT-05 | Chosen Choice must belong to specified Question and that Question to Attempt.Quiz | Implementation hardening; verify DB+app |
| BR-ATT-06 | No sending grading score/is_correct from browser | Security implementation rule |
| BR-GRADE-01 | Only Submitted Attempt is gradeable | Report Listing 3 |
| BR-GRADE-02 | Total = count of Quiz Questions, correct = matching is_correct keys | Report Listing 3 |
| BR-GRADE-03 | Score percent = ROUND(correct*100.0/total,2); sample 4/5=80.0 | Report Listing 3/Q23 |
| BR-GRADE-04 | Grade updates status/counts/pct/timestamp atomically | Report Listing 3 + integrity objective |
| BR-GRADE-05 | Graded Attempt cannot revert or have score altered outside approved lifecycle | Report immutable Graded intent; implement deeper guard |
| BR-GRADE-06 | No re-grade upon repeated POST; concurrency-safe transition | Implementation hardening |

### 4.4 Results & visibility (BR-RES)
| ID | Rule | Authority |
|---|---|---|
| BR-RES-01 | Student sees only their own Graded history ordered newest first | Report US11/Q25 |
| BR-RES-02 | Teacher sees all graded attempts for a Quiz they own | Report US12/Q26 + ownership |
| BR-RES-03 | Result score is identical in Student and Teacher projections | Report v_attempt_summary |
| BR-RES-04 | Attempt count includes repeats; 2 students and 3 attempts in fixture | Report Q25–Q26 |

## 5. State machine (binding)
```mermaid
stateDiagram-v2
  [*] --> Draft
  Draft --> Published: Publish valid quiz
  Published --> Published: read only
```
```mermaid
stateDiagram-v2
  [*] --> InProgress
  InProgress --> Submitted: valid atomic submit
  Submitted --> Graded: valid grading
  Graded --> Graded: read only
```
`Published` không có chiều về `Draft`; `Graded` không có chiều về `Submitted`. Đây không phải chỉ là UI hiding.

## 6. Business conflicts / unresolved policy
- Có được nộp thiếu câu? Report grading lấy mẫu số từ số Question; chưa có AC rõ về unanswered. Đề xuất unanswered tính sai và Submit cho phép thiếu, **chỉ sau khi PO đồng ý**.
- Bao nhiêu attempt tối đa / đồng thời? Report Q25 có ít nhất 2 attempts của 1 Student, không chốt giới hạn hoặc trạng thái song song.
- Có cho sửa quiz title sau tạo? Không có US riêng; không mở rộng US06 mà không CR.
- Quy tắc delete Quiz/Question/Attempt? Không có US; không cung cấp UI xóa trong MVP.
- Cơ chế đăng ký mới? Report có seeded/registered account nhưng không có US registration; ưu tiên seed demo.
- C# rounding midpoint: phải đối chiếu SQL/Python để không tạo drift khi mẫu số thay đổi.

## 7. Traceable business risks
| Risk | Impact | Mitigation |
|---|---|---|
| R-01 Solo dev cap | 24 dev hours/Sprint | Micro-tasks <=4h, same-day yellow flag, RAG Tue/Fri |
| R-02 Scope creep | +22 PPS AI/proctoring | PO CR gate; post-MVP |
| R-03 S3/S4 seam | Submitted schema mismatch | Stub seam contract test S3 |
| R-04 Published key mutation | Score drift | DB trigger + service guard + negative tests |
| R-05 AC ambiguity | Rework | 48h PO clarification SLA |
| R-06 Student bypass | Unauthorized writes | Roles + owner + DB + HTTP security integration |
