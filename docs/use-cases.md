# Use Case Specifications — UC1 to UC4

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## Nguyên tắc
Use Case là business interaction (không tương đương Razor Page). 4 UC chuẩn đã được báo cáo map tới đủ 12 US. Main flow, alternate flow, pre/post condition bên dưới bổ sung detail để phát triển; không tạo thêm UC chính thức.

## Cross-UC flow
```mermaid
flowchart TD
  Login[UC1 Login / role guard] --> Teacher[Teacher workspace]
  Login --> Student[Student workspace]
  Teacher --> Quiz[UC2 Draft -> Questions -> Published]
  Quiz --> Catalog[UC3 Published catalog]
  Student --> Catalog
  Catalog --> Submit[UC3 In Progress -> Submitted]
  Submit --> Grade[UC4 Grading -> Graded]
  Grade --> History[Student personal history]
  Grade --> Class[Teacher class results]
```

## UC1 — Sign In / Out & Role Routing

**Actors:** Teacher, Student  
**Stories:** US01, US02, US03  
**Purpose:** Xác thực danh tính, cấp/thu hồi cookie phiên ở browser, kiểm soát role/ownership cho mọi trang.

**Trigger:** Người dùng mở Login hoặc gửi Logout/route protected.  
**Precondition:** Đã seed/đăng ký trước tài khoản hợp lệ với username + password hash + role.

### Main success scenario
1. GET Login render form (kèm antiforgery cho POST).
2. POST credentials; validate cơ bản, truy vấn user, verify password hash.
3. Create signed/encrypted auth cookie; redirect Teacher/Student dashboard.
4. Authorize các request tiếp theo ở server; use case kiểm tra ownership.
5. POST Logout: sign-out cookie scheme và redirect Login.

### Alternate / exception flows
- Sai tài khoản/password: lỗi chung, không tạo cookie.
- Student truy cập Teacher POST: HTTP 403, 0 DB writes.
- Anonymous truy cập route bảo vệ: challenge/redirect Login.
- Cookie hết hạn hoặc không hợp lệ: không cấp quyền.

**Postcondition:** User hợp lệ có phiên với role; logout kết thúc phiên hiện tại.

**Data/constraints:** users; auth cookie; security claims

**Razor route family:** `/Account/Login, /Account/Logout, /Teacher/*, /Student/*`

**Traceability/tests:** R01, R03/TC04-05, Q01–Q04; HTTP 403 integration chưa được report kiểm chứng

### Sprint-boundary notes
US01/03 của UC1 nằm S1, US02 logout thuộc S3. Sprint 1 có thể có lối vào login nhưng không đánh dấu US02 Done trước S3.

---

## UC2 — Create, Edit Draft & Publish Quiz

**Actors:** Teacher  
**Stories:** US04, US05, US06, US07  
**Purpose:** Tạo Quiz Draft, soạn 4-choice MCQ, sửa khi Draft, Publish khi đầy đủ và khóa bất biến.

**Trigger:** Teacher chọn Create, Add Question, Edit hoặc Publish.  
**Precondition:** Teacher xác thực hợp lệ; Quiz thuộc Teacher nếu thao tác trên bản ghi cũ.

### Main success scenario
1. Create Draft với TRIM(title)>=1.
2. Add Question: stem có nội dung, A–D đủ, đúng một correct key.
3. Edit stem/choice/key chỉ nếu Quiz Draft (US06 thực hiện S5).
4. Publish gate: >=1 Question, mọi Question đúng 4 Choice + 1 key.
5. Đổi status=Published; không cho sửa/unpublish trở lại.

### Alternate / exception flows
- Title chỉ whitespace/empty: validation fail.
- Quiz 0Q, thiếu option hoặc thiếu key: publish fail.
- Published edit/unpublish: LOCK_VIOLATION.
- Teacher không sở hữu Quiz: 403/404 và 0 writes.

**Postcondition:** Published Quiz bất biến, có thể được Student browse/take.

**Data/constraints:** quizzes, questions, choices; partial unique index; publish/lock triggers

**Razor route family:** `/Teacher/Quizzes/Create, /Teacher/Edit/{id}, /Teacher/Publish/{id}`

**Traceability/tests:** TC04, TC05, TC07; Q04–Q14, Q16, Q18–Q20

### Sprint-boundary notes
US04 ở S1, US05/07 ở S2 và US06 hoàn thiện S5; UI edit có thể tồn tại từ S2 để thêm câu hỏi nhưng khả năng sửa câu hỏi hoàn chỉnh thuộc S5.

---

## UC3 — Browse Published Quizzes & Submit

**Actors:** Student  
**Stories:** US08, US09  
**Purpose:** Tìm Quiz Published và nộp Answers đúng chuẩn, chuyển Attempt In Progress→Submitted.

**Trigger:** Student mở Student catalog hoặc chọn Take/Submit.  
**Precondition:** Student xác thực; Quiz Published khi mở và khi tạo Attempt.

### Main success scenario
1. GET Published-only catalog.
2. GET detail không tiết lộ is_correct.
3. Tạo In Progress Attempt gắn đúng student/quiz.
4. Student chọn một Choice cho mỗi Question cần trả lời.
5. POST Submit verify ownership/state/choice-question-quiz integrity.
6. Transaction save Answers + set Submitted, emit stub seam contract trong S3.

### Alternate / exception flows
- Draft direct URL/begin attempt bị chặn.
- Invalid/mismatch choice IDs trả validation error, không ghi partial.
- Double submit/concurrent submit không sinh duplicate row.
- Attempt của người khác bị chặn.

**Postcondition:** Attempt Submitted với Answers nhất quán, sẵn sàng cho grading S4.

**Data/constraints:** quizzes/questions/choices/attempts/answers

**Razor route family:** `/Student/Quizzes, /Student/Take/{id}`

**Traceability/tests:** TC08, TC10-01..; Q15,Q17,Q21–Q22

### Sprint-boundary notes
S3 Submit chưa live-grade: dùng stub seam/contract test để chứng minh payload Submitted tương thích US10; không ghi US10 Done ở S3.

---

## UC4 — Auto-Grade & Review Results

**Actors:** System, Student, Teacher  
**Stories:** US10, US11, US12  
**Purpose:** Chấm điểm chính xác và bất biến; cung cấp history riêng và kết quả lớp theo quyền Teacher.

**Trigger:** Hoàn tất Submit (S4) hoặc mở trang Score/History/Results.  
**Precondition:** Attempt Submitted để grade; Attempt Graded để xem; roles hợp lệ.

### Main success scenario
1. GradeUseCase lấy Attempt Submitted, Question total, Answers + locked keys.
2. Tính correct_count/total_count và score_pct với 2 decimals.
3. Atomic update status Graded cùng scores và graded_at.
4. Student xem latest + prior Graded Attempts mới nhất trước.
5. Teacher xem mọi Graded Attempts của Quiz thuộc sở hữu.

### Alternate / exception flows
- Không grade Attempt sai trạng thái.
- Tránh score drift nếu Published answer key bị thay đổi (DB lock).
- Unauthorized history/results không trả dữ liệu của người khác.
- Empty results hiển thị rõ trạng thái trống.

**Postcondition:** Graded result bất biến và hiển thị nhất quán trong history/review.

**Data/constraints:** attempts, answers, questions, choices, v_attempt_summary

**Razor route family:** `/Student/History, /Teacher/Results/{id}, POST /Student/Take/{id}`

**Traceability/tests:** TC10, Q23–Q26; extra web/immutability tests

### Sprint-boundary notes
Grading+Student history ở S4; Teacher result report hoàn thiện S5. Không coi Q23–Q26 SQLite là bằng chứng web đã hoàn chỉnh.

---
