# Authentication, Authorization & Data-Security Specification

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Decision baseline
ADR-03 picks **ASP.NET Core Signed HttpOnly Cookie Authentication**, server-side RBAC via `Authorize(Roles=...)` and SQLite role guards. **No JWT, no refresh-token endpoint, no REST API**. Built-in Razor POST/handler is enough for server-rendered UI.

## 2. Authentication security contract
- Login receives username/password only over HTTPS; query parameter never carries password.
- Store password using a supported password hashing mechanism with per-user salt; never store reversible password.
- On success, issue protected cookie with NameIdentifier, Name and Role claims. Cookies set HttpOnly and Secure on HTTPS; SameSite selected with CSRF requirements in mind.
- Cookie auth middleware verifies signature/protection before authorizing role. Persist DataProtection key ring in deploy environments; plan key rotation and consistent time settings.
- Logout is POST+antiforgery, sign out of explicit scheme; warn that client cookie deletion is not global stolen-cookie revocation.
- Login throttling/lockout is a **recommended control** if exposed beyond local demo; not a separate User Story in report.

## 3. Authorization matrix
| Operation | Anonymous | Teacher | Student | Ownership condition |
|---|---|---|---|---|
| Login | Allow | Allow | Allow | N/A |
| Logout | Deny/challenge | Allow | Allow | self |
| Create Draft | Deny | Allow | Deny | Teacher identity |
| Add/Edit/Publish Quiz | Deny | Allow | Deny | quizzes.teacher_id |
| Teacher Results | Deny | Allow | Deny | quizzes.teacher_id |
| Browse Published | Deny | Deny | Allow | Published |
| Start/Submit Attempt | Deny | Deny | Allow | attempts.student_id + Published |
| Student History | Deny | Deny | Allow | attempts.student_id |

## 4. Anti-IDOR / ownership
1. Never accept `teacher_id`, `student_id`, `role`, `score_pct`, `is_correct` as authoritative user input.
2. Resolve current user from authenticated claims and optionally validate current account state.
3. Query scoped by both resource ID and owner ID; `FindById` without ownership followed by a forgotten guard is not sufficient.
4. For Student historical results, student_id is always current principal; avoid exposing other students' details.
5. For Student Quiz take, exclude correct-key bits from output and HTML rendered attributes; not simply hide with CSS.

## 5. CSRF & validation
- Razor Pages POST forms use ASP.NET Core antiforgery protection by default; verify tests and markup.
- GET must be side-effect-free. All mutations POST (Create/Add/Edit/Publish/Submit/Logout).
- `[Authorize]` on PageModel or folder; do not assume it applies to individual handler methods.
- Strict allowlist for input models; no model binding directly into EF entities.

## 6. Database defense in depth
- SQLite role triggers and FK, CHECK, UNIQUE constraints and immutability guards form the final defense.
- Row permission is checked in Application; SQLite triggers are not a substitute for server HTTP authorization.
- Publish key immutable; Graded score and answers need hardening tests beyond status trigger.
- Use parameterized EF Core; avoid concatenating values into raw SQL.

## 7. Security negative tests
| Test | Request | Expected |
|---|---|---|
| SEC-01 | Anonymous GET Teacher list | Redirect/challenge Login; no data |
| SEC-02 | Student direct POST Create | 403 and zero quiz rows |
| SEC-03 | Teacher A edit Teacher B quiz | 403/404 and 0 mutation |
| SEC-04 | Student A GET Student B history ID | 403/404, no data |
| SEC-05 | POST without antiforgery | Request rejected; no DB write |
| SEC-06 | Invalid cookie/tampered claims | Challenge/unauthorized, no role escalation |
| SEC-07 | Student submits correct key/score in forged form | Ignored/rejected, score recomputed on server |
| SEC-08 | Published Quiz mutation via direct POST/SQL | Rejected |
| SEC-09 | Graded score/answers mutation via direct endpoint | Rejected |
| SEC-10 | Invalid role Admin inserted in users | DB rejects CHECK |

## 8. Sensitive data & logging
- Do not log passwords, cookie values, answer keys sent to Students, private class results in production log.
- Store UTC timestamp; record operational correlation ID and safely scoped IDs; include exception class, not SQL dump to UI.
- No AI question generation or student surveillance in MVP.
