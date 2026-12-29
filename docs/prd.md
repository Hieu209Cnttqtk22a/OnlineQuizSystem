# Product Requirements Document (PRD) — Online Quiz System

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Product Vision
Cho phép Teacher tạo và Publish quiz trắc nghiệm bốn lựa chọn, Student nộp bài và nhận điểm ngay; giảm chấm/nhập điểm thủ công mà không cần một LMS lớn.

**G1:** Teacher có thể tạo, validate và Publish một quiz mẫu 5 câu, mỗi câu A–D có 1 key. **G2:** Student chỉ thấy Published, submit, chấm điểm 4/5=80% và xem history; Teacher xem kết quả lớp.

## 2. Bối cảnh & phạm vi
- **Actors:** Teacher và Student; không có Admin trong MVP.
- **Cần có:** Login/logout, RBAC, Draft quiz, Add/Edit questions, Publish/lock, Published catalog, submit, auto grade, history, teacher results.
- **Không có:** native mobile, AI generate, proctoring, LMS/school sync, payments/subscriptions, microservices, REST API, JWT.
- **Triển khai:** ASP.NET Core Razor Pages monolith; EF Core+SQLite; cookie login; roles on server.
- **Hành vi quan trọng:** `Quiz: Draft -> Published` một chiều; `Attempt: In Progress -> Submitted -> Graded` một chiều.

## 3. SMART goals (theo Table 1.1)
| ID | Goal | Target | Evidence planned |
|---|---|---|---|
| OBJ-01 | G1 | US01/03/04 trong S1 | R01/R03/R04, TC04, HTTP 403 + 0 writes |
| OBJ-02 | G1 | Quiz 4-choice + key + Publish trong R1 (S2) | Q05–Q20 |
| OBJ-03 | G2 | Submit + auto-grade trong R2 (S4) | Q21–Q24 |
| OBJ-04 | G2 | Student history & Teacher review trong R3 (S5) | Q25–Q26 |
| OBJ-05 | Business | 48 PPS trong 5 Sprints, CapEx 8M VND | Planned, not completed evidence |

## 4. Baseline backlog theo Sprint
| Sprint | Release | US | PPS | Deliverable |
|---|---|---|---|---|
| S1 | R1 | US01, US03, US04 | 11.0 | Login, RBAC, Draft |
| S2 | R1 | US05, US07 | 9.5 | Add MCQ, Publish/lock |
| S3 | R2 | US02, US08, US09 | 11.0 | Logout, browse, submit + seam test |
| S4 | R2 | US10, US11 | 8.0 | Grading, history |
| S5 | R3 | US06, US12 | 8.5 | Draft edit, teacher results + regression |

Tổng **12 US**, **48.0 PPS**, 3 releases, 5 sprints × 2 tuần. 11 PPS/Sprint cap (55 PPS envelope, 7 PPS nominal reserve). 20 team-hours/tuần, trong đó Dev 12 giờ/tuần.

## 5. Chức năng & UC
| UC | Tên | Story | Actor |
|---|---|---|---|
| UC1 | Sign In / Out & Role Routing | US01, US02, US03 | Teacher, Student |
| UC2 | Create, Edit Draft & Publish Quiz | US04, US05, US06, US07 | Teacher |
| UC3 | Browse Published Quizzes & Submit | US08, US09 | Student |
| UC4 | Auto-Grade & Review Results | US10, US11, US12 | System, Student, Teacher |

## 6. NFRs
| NFR | Yêu cầu | Phương pháp kiểm chứng |
|---|---|---|
| NFR-01 Security | Role guards server-side; hashed password; POST antiforgery | Integration HTTP + negative RBAC |
| NFR-02 Integrity | FK ON; partial unique key; immutable Published/Graded | SQLite schema/trigger regression |
| NFR-03 Accuracy | 0.00% grading drift vs SQL ground truth | US10 arithmetic cross-check |
| NFR-04 Performance/Backup | CRUD/grading <200ms local (target); backup/restore <50ms; row parity | Benchmark trên môi trường tương ứng; số 0.56/0.62ms là mẫu 1 run |
| NFR-05 Usability | Bootstrap 5 responsive, lifecycle labels, validation rõ | PO UAT + screen review |
| NFR-06 Maintainability | Clean/SOLID, 3-ring mapping; isolated SQLite tests; 6-stage CI planned | Architecture checks + CI |

## 7. Acceptance policy
Không ghi DONE chỉ vì Q01–Q26 PASS trên SQLite. Mỗi US cần chạy được từ Razor Pages, AC đạt, automated tests/CI đạt và PO review có bằng chứng. Chi tiết `quality/definition-of-done.md`.

## 8. Tài chính (số liệu kế hoạch, không phải actual)
CapEx 8,000,000 VND; OpEx 200,000 VND/quý; Year-1 cost 8,800,000; Year-1 gross benefit 12,800,000; ROI base +45.45%; downside -20% benefit ROI +16.36%; payback ~8 tháng sau phát hành. Không giả nhận ROI đã đạt tại thời điểm code.

## 9. Out of scope và kiểm soát scope
CR-02 AI question generation (rejected/post-MVP), CR-03 webcam proctoring (rejected/post-MVP), CR-04 native mobile+LMS sync (rejected/post-MVP). CR-01 title guard + S3 seam test (approved clarification). Các chức năng mới phải có CR và PO approval.
