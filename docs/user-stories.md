# User Stories — 12 US Detailed Implementation Specification

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## Quy ước đọc
Các AC dưới đây là **chi tiết hóa triển khai** từ Tables 2.3–2.5 và Appendix C. Những mục có từ "đề xuất" là hardening mới cần PO review nếu thay đổi hành vi; không tự ghi vào backlog base. Ghi evidence thật khi triển khai, không dùng chữ PASS của báo cáo SQLite thay cho PASS của app.

## US01 — Role-Based Sign In (Đăng nhập theo vai trò)

**Sprint:** S1 · **Release:** R1 · **PPS:** 3.5 · **UC:** UC1 · **Actor:** Teacher / Student

**User intent:** Đăng nhập bằng username/password và được điều hướng đúng workspace.

**Tiền điều kiện**
- Tài khoản hợp lệ tồn tại trong users với vai trò Teacher hoặc Student.

**Input / command**
- username
- password (chỉ nhận ở request, không lưu thô)

**Main flow**
1. GET /Account/Login hiển thị form và antiforgery token.
2. POST kiểm tra input và tìm user theo username.
3. Xác minh password với password_hash an toàn.
4. Nếu hợp lệ tạo cookie xác thực HttpOnly, chứa claim NameIdentifier/Role/Name và redirect dựa trên Role.

**Acceptance Criteria (AC chi tiết hóa)**
| No | Expected behavior |
|---|---|
| US01-AC01 | Teacher login hợp lệ chuyển tới /Teacher/Quizzes. |
| US01-AC02 | Student login hợp lệ chuyển tới /Student/Quizzes. |
| US01-AC03 | Sai thông tin phải báo lỗi chung và không tạo session. |
| US01-AC04 | Username UNIQUE, role chỉ Teacher/Student được enforce trong SQLite. |

**Negative / edge cases**
- Sai mật khẩu / không tồn tại / field rỗng không tạo cookie.
- Không tiết lộ mật khẩu, hash, hoặc câu trả lời về tài khoản có tồn tại hay không.

**Database:** users

**Layer mapping:** Application: SignInUseCase / IPasswordVerifier / IUserRepository; Web: Login PageModel và Cookie SignIn; Infrastructure: EF user lookup + password hasher.

**Test links:** R01; Q01–Q03 (SQLite); HTTP integration: cookie/login

**Done evidence cần lưu:** PR URL, commit SHA, successful CI run, test reports, màn hình/demo record và quyết định PO (chưa tồn tại lúc phát hành đặc tả).

---

## US02 — Secure Sign Out (Đăng xuất bảo mật)

**Sprint:** S3 · **Release:** R2 · **PPS:** 3.0 · **UC:** UC1 · **Actor:** Teacher / Student

**User intent:** Kết thúc phiên đăng nhập và không tiếp tục truy cập tài nguyên đã bảo vệ.

**Tiền điều kiện**
- Người dùng có Authentication Cookie hợp lệ.

**Input / command**
- POST /Account/Logout + antiforgery

**Main flow**
1. POST Logout yêu cầu antiforgery token.
2. Gọi HttpContext.SignOutAsync với đúng cookie scheme.
3. Dọn session liên quan (nếu hệ thống dùng session).
4. Redirect /Account/Login; thử trang bảo vệ phải được challenge lại.

**Acceptance Criteria (AC chi tiết hóa)**
| No | Expected behavior |
|---|---|
| US02-AC01 | Cookie đăng nhập bị xóa/hết hiệu lực từ trình duyệt hiện tại. |
| US02-AC02 | Truy cập trang được bảo vệ sau logout phải yêu cầu đăng nhập. |
| US02-AC03 | Không dùng GET gây side effect để logout. |

**Negative / edge cases**
- Logout từ trình duyệt chưa login xử lý an toàn.
- Cookie bị sao chép trước logout không tự động bị thu hồi trên server: cần session revocation nếu sau này có yêu cầu.

**Database:** Không ghi bảng nghiệp vụ

**Layer mapping:** Application: SignOut workflow; Web: Logout PageModel + SignOutAsync; Infrastructure: Cookie auth configuration.

**Test links:** Web integration: logout, challenge, no auth reuse (chưa có Q riêng)

**Done evidence cần lưu:** PR URL, commit SHA, successful CI run, test reports, màn hình/demo record và quyết định PO (chưa tồn tại lúc phát hành đặc tả).

---

## US03 — Role-Based Access Control (Phân quyền Teacher/Student)

**Sprint:** S1 · **Release:** R1 · **PPS:** 3.5 · **UC:** UC1 · **Actor:** Teacher / Student

**User intent:** Từ chối mọi thao tác trái vai trò, kể cả direct URL và forged POST.

**Tiền điều kiện**
- Server đã cấu hình Authentication + Authorization middleware.

**Input / command**
- Claims Role
- Resource ID cần kiểm tra ownership

**Main flow**
1. Protect /Teacher/* bằng policy Teacher, /Student/* bằng policy Student.
2. Trong Use Case xác thực current user và quyền sở hữu quiz/attempt.
3. DB guard đảm bảo Student không tạo quiz dưới teacher_id của chính họ.
4. Không ghi dữ liệu nếu thiếu quyền.

**Acceptance Criteria (AC chi tiết hóa)**
| No | Expected behavior |
|---|---|
| US03-AC01 | Student POST vào Teacher Create được từ chối HTTP 403 (khi đã xác thực) và 0 DB writes. |
| US03-AC02 | Teacher không được gọi Student-only mutation. |
| US03-AC03 | Chưa login phải challenge (cookie auth thường redirect). |
| US03-AC04 | Role dữ liệu chỉ Teacher/Student. |
| US03-AC05 | Teacher A không được sửa Quiz Teacher B (ownership hardening đề xuất). |

**Negative / edge cases**
- UI ẩn nút không thay thế authorization.
- Không nhận user_id/teacher_id/student_id từ form làm nguồn xác thực.

**Database:** users, quizzes, attempts

**Layer mapping:** Web: folder authorization + [Authorize]; Application: ICurrentUser + ownership checks; Infrastructure: DB role triggers.

**Test links:** TC04-05 / R03; Q03–Q04 DB; HTTP 403 web integration chưa có bằng chứng trong report

**Done evidence cần lưu:** PR URL, commit SHA, successful CI run, test reports, màn hình/demo record và quyết định PO (chưa tồn tại lúc phát hành đặc tả).

---

## US04 — Create Draft Quiz (Tạo Quiz nháp)

**Sprint:** S1 · **Release:** R1 · **PPS:** 4.0 · **UC:** UC2 · **Actor:** Teacher

**User intent:** Tạo Quiz Draft có title hợp lệ, lưu bền vững để tiếp tục soạn thảo.

**Tiền điều kiện**
- Teacher đã login, quyền tạo quiz được xác nhận.

**Input / command**
- title
- teacher_id lấy từ Claims

**Main flow**
1. Teacher mở /Teacher/Quizzes/Create.
2. Trim title, yêu cầu LENGTH >= 1; chuỗi Q hợp lệ, whitespace-only không hợp lệ.
3. Tạo quizzes(title, teacher_id, status=Draft, created_at).
4. Lưu và redirect trang Teacher Quiz/Edit; reload vẫn thấy bản ghi.

**Acceptance Criteria (AC chi tiết hóa)**
| No | Expected behavior |
|---|---|
| US04-AC01 | Week 1 Math Quiz tạo Draft thành công. |
| US04-AC02 | Q (một ký tự) tạo Draft thành công. |
| US04-AC03 | Chuỗi chỉ khoảng trắng và chuỗi rỗng bị từ chối, 0 writes. |
| US04-AC04 | Tồn tại sau đóng/mở lại DB / reload. |
| US04-AC05 | Student không thể tạo quiz. |

**Negative / edge cases**
- Title null/trim rỗng trả validation message.
- teacher_id giả mạo bị bỏ qua.

**Database:** quizzes

**Layer mapping:** Domain: Quiz.CreateDraft; Application: CreateDraftQuizUseCase; Infrastructure: QuizRepository + SQL CHECK; Web: Teacher/Quizzes/Create.

**Test links:** TC04-01..05 / R04; Q04–Q09

**Done evidence cần lưu:** PR URL, commit SHA, successful CI run, test reports, màn hình/demo record và quyết định PO (chưa tồn tại lúc phát hành đặc tả).

---

## US05 — Add 4-Option MCQ & Answer Key (Thêm câu hỏi với bốn lựa chọn)

**Sprint:** S2 · **Release:** R1 · **PPS:** 5.0 · **UC:** UC2 · **Actor:** Teacher

**User intent:** Soạn câu hỏi với bốn lựa chọn A–D và một đáp án đúng cho Quiz Draft.

**Tiền điều kiện**
- Quiz có status Draft và thuộc Teacher hiện tại.

**Input / command**
- quiz_id
- question_no
- stem
- choice_text A–D
- correct label A/B/C/D

**Main flow**
1. Kiểm tra quyền sở hữu quiz và status Draft.
2. Kiểm tra stem trim>=1, 4 lựa chọn A–D không rỗng, correct label thuộc A–D.
3. Tạo questions và choices trong một transaction.
4. Enforce UNIQUE(question_id,label) và partial UNIQUE correct index.

**Acceptance Criteria (AC chi tiết hóa)**
| No | Expected behavior |
|---|---|
| US05-AC01 | 5 câu tạo được 20 choices/5 correct keys (fixture mẫu). |
| US05-AC02 | Mỗi Question có đúng 4 choices A–D theo AC. |
| US05-AC03 | Từ chối insert đáp án đúng thứ hai trên cùng Question. |
| US05-AC04 | Từ chối thêm vào Published Quiz. |

**Negative / edge cases**
- Câu hỏi/đáp án rỗng; nhãn thiếu/trùng; correct key không tồn tại.
- Lỗi trong insert choice phải rollback question cùng transaction.

**Database:** questions, choices, quizzes

**Layer mapping:** Domain: Question/Choice; Application: AddQuestionUseCase; Infrastructure: transaction, partial unique index; Web: Teacher/Edit handler.

**Test links:** TC05-01..02; Q11–Q12

**Done evidence cần lưu:** PR URL, commit SHA, successful CI run, test reports, màn hình/demo record và quyết định PO (chưa tồn tại lúc phát hành đặc tả).

---

## US06 — Edit Question in Draft (Sửa câu hỏi khi Quiz còn Draft)

**Sprint:** S5 · **Release:** R3 · **PPS:** 4.5 · **UC:** UC2 · **Actor:** Teacher

**User intent:** Sửa stem, lựa chọn hoặc answer key trước Publish, không sửa được sau Publish.

**Tiền điều kiện**
- Teacher sở hữu Quiz; Quiz status Draft khi bắt đầu và khi commit.

**Input / command**
- question_id
- stem
- choice texts
- correct key

**Main flow**
1. Load Question kèm Quiz và ownership.
2. Kiểm tra Quiz status Draft ngay trước cập nhật.
3. Validate nội dung và lựa chọn; đổi correct key an toàn trong transaction.
4. Save; DB triggers chặn các UPDATE khi Quiz Published.

**Acceptance Criteria (AC chi tiết hóa)**
| No | Expected behavior |
|---|---|
| US06-AC01 | Có thể sửa stem khi Draft và đọc lại được (Q13). |
| US06-AC02 | Có thể sửa choices/key khi Draft và vẫn đúng một đáp án. |
| US06-AC03 | Đổi stem/key sau Published bị chặn ở service + DB. |
| US06-AC04 | Teacher khác không được sửa Quiz. |

**Negative / edge cases**
- Concurrent Publish/Edit phải không ghi thay đổi sau Publish.
- Tránh tạm thời tạo hai correct keys vi phạm partial index.

**Database:** questions, choices, quizzes

**Layer mapping:** Application: EditDraftQuestionUseCase; Domain: DraftOnly guard; Infrastructure: ordered key update + DB triggers; Web: Teacher/Edit.

**Test links:** Q13; Q18–Q20; concurrency/ownership tests bổ sung

**Done evidence cần lưu:** PR URL, commit SHA, successful CI run, test reports, màn hình/demo record và quyết định PO (chưa tồn tại lúc phát hành đặc tả).

---

## US07 — Publish Quiz & Lock Keys (Publish Quiz và khóa đáp án)

**Sprint:** S2 · **Release:** R1 · **PPS:** 4.5 · **UC:** UC2 · **Actor:** Teacher

**User intent:** Chỉ công bố Quiz hợp lệ và khóa vĩnh viễn stems/choices/keys.

**Tiền điều kiện**
- Quiz tồn tại, thuộc Teacher, status Draft.

**Input / command**
- quiz_id

**Main flow**
1. Kiểm tra sở hữu và status Draft.
2. Validate >=1 Question; từng Question có đúng 4 Choices và đúng 1 Correct Key.
3. Trong transaction đổi status=Published và published_at.
4. Triggers từ chối mọi thay đổi bất hợp lệ sau Publish và không cho revert.

**Acceptance Criteria (AC chi tiết hóa)**
| No | Expected behavior |
|---|---|
| US07-AC01 | Quiz 0 câu không được Publish. |
| US07-AC02 | Quiz có Question thiếu Choices/Key không được Publish. |
| US07-AC03 | Quiz hợp lệ Published thành công. |
| US07-AC04 | Không sửa stem/choices/key, không unpublish sau Publish. |

**Negative / edge cases**
- Double Publish và cạnh tranh Edit/Publish không gây tình trạng một phần.
- Không coi 5 câu là điều kiện bắt buộc vì AC báo cáo chỉ >=1; 5 câu là demo.

**Database:** quizzes, questions, choices

**Layer mapping:** Domain: PublishPolicy; Application: PublishQuizUseCase; Infrastructure: trg_quiz_validate_before_publish + lock triggers.

**Test links:** TC07-01..04; Q10,Q14,Q16,Q18–Q20

**Done evidence cần lưu:** PR URL, commit SHA, successful CI run, test reports, màn hình/demo record và quyết định PO (chưa tồn tại lúc phát hành đặc tả).

---

## US08 — Browse Published Quizzes (Xem danh sách bài đã Published)

**Sprint:** S3 · **Release:** R2 · **PPS:** 3.0 · **UC:** UC3 · **Actor:** Student

**User intent:** Student chỉ tìm và mở bài đã Published, Draft hoàn toàn ẩn.

**Tiền điều kiện**
- Student login.

**Input / command**
- page/list filter (nếu cần; mở rộng UI không đổi scope)

**Main flow**
1. GET /Student/Quizzes đọc danh sách WHERE status=Published.
2. Hiển thị title và thông tin cho phép.
3. GET detail cũng check Published.
4. Không trả correct key/is_correct cho Student.

**Acceptance Criteria (AC chi tiết hóa)**
| No | Expected behavior |
|---|---|
| US08-AC01 | Published xuất hiện trong catalog. |
| US08-AC02 | Draft không xuất hiện. |
| US08-AC03 | Direct URL tới Draft không mở được để làm. |
| US08-AC04 | Query không để lộ đáp án đúng. |

**Negative / edge cases**
- Không có quiz Published hiển thị empty state.
- Teacher-only account không dùng student-taking route.

**Database:** quizzes, questions, choices (projection không có key)

**Layer mapping:** Application: BrowsePublishedQuizzesQuery; Infrastructure: filtered read model; Web: Student/Quizzes.

**Test links:** TC08-01..02; Q15,Q17; web direct URL

**Done evidence cần lưu:** PR URL, commit SHA, successful CI run, test reports, màn hình/demo record và quyết định PO (chưa tồn tại lúc phát hành đặc tả).

---

## US09 — Take & Submit Quiz Attempt (Làm và nộp bài)

**Sprint:** S3 · **Release:** R2 · **PPS:** 5.0 · **UC:** UC3 · **Actor:** Student

**User intent:** Tạo Attempt, chọn đáp án và lưu nộp bài nguyên tử ở status Submitted.

**Tiền điều kiện**
- Student login; Quiz Published.

**Input / command**
- quiz_id
- attempt_id
- question_id->choice_id (không gửi score hoặc correct key)

**Main flow**
1. Tạo Attempt(status=In Progress) cho Student và Published Quiz.
2. Render câu hỏi và Choice texts, không trả is_correct.
3. Khi POST Submit: kiểm tra ownership + trạng thái + integrity mỗi Choice thuộc Question và Question thuộc Quiz.
4. Lưu Answers và chuyển In Progress->Submitted nguyên tử; Sprint 3 dùng stub seam test cho US10.

**Acceptance Criteria (AC chi tiết hóa)**
| No | Expected behavior |
|---|---|
| US09-AC01 | Student tạo được Attempt cho Published Quiz. |
| US09-AC02 | Answers được persist atomically; status Submitted. |
| US09-AC03 | Không tạo Attempt cho Draft Quiz. |
| US09-AC04 | Không được nhảy thẳng In Progress->Graded. |

**Negative / edge cases**
- Student A không sửa Attempt của B.
- Submit lặp/trùng, câu trả lời sai Question, sai Choice phải không gây dữ liệu bất nhất.
- Chính sách câu bỏ trống và số Attempt song song cần PO quyết định.

**Database:** attempts, answers, quizzes, questions, choices

**Layer mapping:** Application: StartAttemptUseCase/SubmitAttemptUseCase; Infrastructure: EF transaction + constraints; Web: Student/Take.

**Test links:** TC08-01..02; Q15,Q21–Q22; seam-contract test S3

**Done evidence cần lưu:** PR URL, commit SHA, successful CI run, test reports, màn hình/demo record và quyết định PO (chưa tồn tại lúc phát hành đặc tả).

---

## US10 — Deterministic Auto-Grading (Chấm điểm tự động)

**Sprint:** S4 · **Release:** R2 · **PPS:** 4.0 · **UC:** UC4 · **Actor:** System (kích hoạt từ Student Submit)

**User intent:** Chấm Attempt Submitted chính xác, lưu correct/total/percent và Graded bất biến.

**Tiền điều kiện**
- Attempt status Submitted; Quiz Published với key đã khóa.

**Input / command**
- attempt_id (trusted from workflow)

**Main flow**
1. Lấy đúng số Question làm total_count.
2. Join Answers với Choices để đếm correct_count chỉ khi choice cùng question và is_correct=1.
3. Tính ROUND(correct*100.0/total,2) tương thích SQL/Python; trong C# dùng decimal và explicit rounding strategy.
4. Ghi correct_count,total_count,score_pct,graded_at và status Graded trong transaction.

**Acceptance Criteria (AC chi tiết hóa)**
| No | Expected behavior |
|---|---|
| US10-AC01 | 4/5 = 80.0%, 5/5 = 100%, 3/5 = 60% với 0.00% drift trên fixture. |
| US10-AC02 | Không grade nếu status chưa Submitted. |
| US10-AC03 | Graded không revert/chấm trùng. |
| US10-AC04 | Không cho client gửi score làm kết quả. |

**Negative / edge cases**
- Attempt not found, total zero, concurrent grade, DB exception.
- Bảo vệ score fields và Answers đã Graded; SQL trigger report hiện không tự chứng minh mọi cột bất biến.

**Database:** attempts, answers, questions, choices

**Layer mapping:** Domain: GradingPolicy/Attempt; Application: GradeAttemptUseCase; Infrastructure: transaction/guard; Web: workflow sau Submit.

**Test links:** TC10-01..04; Q21,Q23–Q24; independent grading cross-check

**Done evidence cần lưu:** PR URL, commit SHA, successful CI run, test reports, màn hình/demo record và quyết định PO (chưa tồn tại lúc phát hành đặc tả).

---

## US11 — Student Score & History (Xem điểm và lịch sử cá nhân)

**Sprint:** S4 · **Release:** R2 · **PPS:** 4.0 · **UC:** UC4 · **Actor:** Student

**User intent:** Xem điểm vừa chấm và các Attempt cũ, không thấy dữ liệu của người khác.

**Tiền điều kiện**
- Student login; có Attempt Graded hoặc empty state.

**Input / command**
- CurrentUser.StudentId (không lấy identity từ query string)

**Main flow**
1. GET history lấy Graded Attempts qua v_attempt_summary.
2. Filter student_id = CurrentUser.Id và order newest-first.
3. Hiển thị quiz_title, correct_count/total_count, score_pct, graded_at.
4. Chi tiết điểm mới nhất sau US10.

**Acceptance Criteria (AC chi tiết hóa)**
| No | Expected behavior |
|---|---|
| US11-AC01 | Xem latest Attempt và những Attempt trước đó. |
| US11-AC02 | Fixture hiển thị 100% (Attempt 2) trước 80% (Attempt 1). |
| US11-AC03 | Chỉ truy cập lịch sử cá nhân, không thể qua URL đọc của người khác. |

**Negative / edge cases**
- Không có kết quả: empty state.
- Attempt không Graded không hiển thị điểm như đã chấm.

**Database:** v_attempt_summary + attempts, quizzes, users

**Layer mapping:** Application: GetStudentHistoryQuery/GetAttemptResultQuery; Infrastructure: read model; Web: Student/History.

**Test links:** Q25; history authorization integration

**Done evidence cần lưu:** PR URL, commit SHA, successful CI run, test reports, màn hình/demo record và quyết định PO (chưa tồn tại lúc phát hành đặc tả).

---

## US12 — Teacher Review Class Results (Giáo viên xem kết quả cả lớp)

**Sprint:** S5 · **Release:** R3 · **PPS:** 4.0 · **UC:** UC4 · **Actor:** Teacher

**User intent:** Teacher xem mọi Graded Attempt của Quiz mình quản lý.

**Tiền điều kiện**
- Teacher login và sở hữu Quiz Published.

**Input / command**
- quiz_id từ route nhưng phải kiểm tra teacher_id

**Main flow**
1. Kiểm tra ownership Teacher + Quiz Published.
2. Query v_attempt_summary theo quiz_id/teacher_id + status Graded.
3. Hiển thị username, correct/total, score_pct cho tất cả Attempts.
4. Cho phép cùng Student nhiều lần làm; không tự gộp thành điểm mới nhất.

**Acceptance Criteria (AC chi tiết hóa)**
| No | Expected behavior |
|---|---|
| US12-AC01 | Hiển thị ít nhất hai Student trong fixture. |
| US12-AC02 | Fixture đúng 3 Attempt: student1 80/100 và student2 60. |
| US12-AC03 | Không xem được Quiz Teacher khác. |
| US12-AC04 | Không cho sửa điểm qua màn hình review. |

**Negative / edge cases**
- Không có Graded Attempt: empty state.
- Không có quyền: 403 hoặc 404 không rò thông tin.

**Database:** v_attempt_summary + quizzes, attempts, users

**Layer mapping:** Application: GetTeacherQuizResultsQuery; Infrastructure: scoped read view; Web: Teacher/Results/{id}.

**Test links:** Q26; ownership test; reporting projection test

**Done evidence cần lưu:** PR URL, commit SHA, successful CI run, test reports, màn hình/demo record và quyết định PO (chưa tồn tại lúc phát hành đặc tả).

---
