# ERD & Data Integrity Contract — Six-Table SQLite

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Status and source precision
Report đã kiểm chứng một SQLite 3.55.0 core gồm **6 bảng, 9 triggers, 1 partial unique index, 1 shared summary view, 26/26 SQLite assertions**. Tài liệu này mô tả **logical contract** và ví dụ migration triển khai; **không khẳng định** SQL đầy đủ bên dưới là bản dump nguyên văn từ `verify_core.py`. Phải đối chiếu source/test khi migration thực sự được viết.

## 2. Relational diagram
```mermaid
erDiagram
  USERS ||--o{ QUIZZES : owns
  USERS ||--o{ ATTEMPTS : submits
  QUIZZES ||--o{ QUESTIONS : contains
  QUESTIONS ||--o{ CHOICES : has
  QUIZZES ||--o{ ATTEMPTS : is_taken
  ATTEMPTS ||--o{ ANSWERS : contains
  QUESTIONS ||--o{ ANSWERS : answered
  CHOICES ||--o{ ANSWERS : selected
  USERS { int user_id PK
          string username UK
          string password_hash
          string role
          string full_name }
  QUIZZES { int quiz_id PK
            int teacher_id FK
            string title
            string status
            datetime created_at
            datetime published_at }
  QUESTIONS { int question_id PK
              int quiz_id FK
              int question_no
              string stem }
  CHOICES { int choice_id PK
            int question_id FK
            string label
            string choice_text
            bool is_correct }
  ATTEMPTS { int attempt_id PK
             int quiz_id FK
             int student_id FK
             string status
             int correct_count
             int total_count
             decimal score_pct }
  ANSWERS { int answer_id PK
            int attempt_id FK
            int question_id FK
            int choice_id FK }
```

## 3. Data dictionary and constraints
| Table | PK/FK | Critical fields & rules | Stories |
|---|---|---|---|
| users | PK user_id | username UNIQUE CHECK trimmed >=3; role IN (Teacher,Student); password_hash; full_name | US01–03 |
| quizzes | PK quiz_id; teacher_id FK users | title trimmed>=1; status Draft/Published; created_at; published_at; owner Teacher; Published lock | US04/07 |
| questions | PK question_id; quiz_id FK quizzes | question_no >=1; stem trimmed>=1; UNIQUE(quiz_id,question_no); lock after Publish | US05/06 |
| choices | PK choice_id; question_id FK questions | label A–D; choice_text trimmed>=1; is_correct 0/1; UNIQUE(question_id,label); partial UNIQUE WHERE is_correct=1 | US05/06/07 |
| attempts | PK attempt_id; quiz_id/student_id FK | status In Progress/Submitted/Graded; counts; 0..100 score; timestamps; one-way | US09/10/11 |
| answers | PK answer_id; attempt_id/question_id/choice_id FK | UNIQUE(attempt_id,question_id); belongs-to consistency | US09/10 |

## 4. SQLite invariants / migration checklist
1. `PRAGMA foreign_keys=ON` phải bật cho **mỗi connection** (EF Core SQLite connection initialization phải được kiểm chứng).
2. Unique username; valid roles; validated Draft title; valid Question stem; valid Choice label.
3. `CREATE UNIQUE INDEX idx_one_correct_choice_per_question ON choices(question_id) WHERE is_correct = 1;` bảo vệ **at most 1** key.
4. `trg_quiz_validate_before_publish` kiểm tra Quiz có >=1 Q, mỗi Q có 4 Choices và đúng 1 key.
5. `trg_choice_lock_published_update` chặn update Choices cho Published Quiz; tương tự phải chặn insert/delete và updates của Questions cũng như đảo status.
6. `trg_attempt_one_way_status` chặn In Progress→Graded, Submitted→In Progress, Graded→trạng thái khác.
7. `trg_quiz_teacher_role_only` bảo vệ Teacher ownership role (Q04). Các trigger còn lại trong tổng số **9 trigger** phải đối chiếu script thực thi gốc trước khi ghi mã migration chốt.
8. `answers` nhất quán: question_id phải thuộc Attempt.Quiz, choice_id phải thuộc question_id. FK đơn giản một cột không đủ chứng minh điều này; validate ở app và cân nhắc composite FK hoặc trigger.
9. Không cập nhật score fields/answers của Graded Attempt. Đây là integrity hardening phù hợp mục tiêu báo cáo; bổ sung kiểm thử ngoài Q01–Q26.
10. Mỗi migration phải có integration test trên SQLite thật, không dùng EF InMemory thay thế.

## 5. Verified SQL excerpts from report (short patterns)
```sql
CREATE UNIQUE INDEX idx_one_correct_choice_per_question
ON choices(question_id) WHERE is_correct = 1;

-- Publish gate must assert:
-- (a) >= 1 question; (b) exactly 4 choices per question;
-- (c) exactly 1 choice where is_correct = 1 per question.
-- Full trigger definitions: report Listing 1 / verify_core.py.
```

### Status guard logic (behavioral truth table)
| Entity | Old | New / Mutation | Outcome |
|---|---|---|---|
| Quiz | Draft | Published with complete questions | ALLOW |
| Quiz | Draft | Published with incomplete questions | REJECT PUBLISH_INVALID |
| Quiz | Published | Draft or any question/choice mutation | REJECT LOCK_VIOLATION |
| Attempt | In Progress | Submitted | ALLOW |
| Attempt | In Progress | Graded | REJECT STATE_INVALID |
| Attempt | Submitted | Graded | ALLOW |
| Attempt | Graded | Submitted / In Progress | REJECT STATE_INVALID |

## 6. `v_attempt_summary` shared SQL view
Theo Listing 1, view joins `attempts a` + `quizzes q` + `users u`, trả attempt_id, quiz_id/title/teacher_id, student_id/username, status, correct_count/total_count/score_pct, submitted_at, graded_at. Dùng cùng read model cho:
- `Student/History`: `WHERE student_id=@currentUserId AND status='Graded' ORDER BY graded_at DESC, attempt_id DESC`.
- `Teacher/Results/{id}`: `WHERE quiz_id=@quizId AND teacher_id=@currentTeacherId AND status='Graded'`.
Không expose key/is_correct lên DTO Student.

## 7. Transaction boundaries
- **Add Question:** insert Question + 4 Choices atomically.
- **Change Answer Key in Draft:** reset previous correct + set new correct within single transaction; write order respects partial index.
- **Publish:** revalidate and update status atomically; no race with Edit.
- **Submit:** validate complete selected data; insert Answers + mark Submitted atomically.
- **Grade:** query locked keys, compute and persist scores + mark Graded atomically; conditional update/retry-safe.

## 8. Data migration and backup
EF Core migration may use `migrationBuilder.Sql(...)` for triggers/views/index. Add migration test that creates fresh SQLite DB and runs Q-compatible assertions. Backup via SQLite Online Backup API, not copying an open WAL file blindly. Report's one-run benchmark: 57,344 bytes; backup 0.56ms, restore 0.62ms; 100% row parity (3 users, 2 quizzes, 6 questions, 23 choices, 3 attempts, 15 answers). These times are **not guaranteed SLA on production hardware**.

## 9. Sample fixture for integration tests
- Users: teacher1/Teacher, student1/Student, student2/Student.
- Quiz 1: Week 1 Math Quiz, Published, 5 questions, 20 choices, 5 keys.
- Quiz 2: Q, Draft, 1 question / 3 choices in report final DB snapshot (fixture testing incomplete Publish).
- Graded attempts: student1 4/5→80%; student1 5/5→100%; student2 3/5→60%.
- Source assertion mapping: see `quality/test-cases.md` (Q01–Q26).
