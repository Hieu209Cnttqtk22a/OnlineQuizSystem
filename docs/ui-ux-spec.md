# UI/UX Specification — ASP.NET Core Razor Pages / Bootstrap

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Design principles
- Desktop and mobile **browser responsive**, not native mobile.
- Strong role distinction: Teacher vs Student navigation. No Admin tab.
- Prioritize form clarity, reliable validation, status chips, keyboard focus and accessibility.
- Plain POST/Redirect/GET interactions; JavaScript optional for micro-interactions, never a required SPA or REST API.
- No correct-answer hints on Student taking page before grading.

## 2. Navigation / screen map
```mermaid
flowchart LR
 Login[SCR-AUTH-01 Login] -->|Teacher| TeacherList[SCR-TCH-01 Quiz List]
 Login -->|Student| StudentList[SCR-STU-01 Published Catalog]
 TeacherList --> Create[SCR-TCH-02 Create Draft]
 Create --> Edit[SCR-TCH-03 MCQ Editor]
 Edit --> Publish[SCR-TCH-04 Publish Confirmation]
 TeacherList --> Results[SCR-TCH-05 Class Results]
 StudentList --> Take[SCR-STU-02 Take Quiz]
 Take --> Score[SCR-STU-03 Grade Result]
 Score --> History[SCR-STU-04 History]
```

## 3. Screen catalog
| Screen ID | Route / Razor Page | Role | US | Main elements |
|---|---|---|---|---|
| SCR-AUTH-01 | /Account/Login | Anonymous | US01 | username/password, validation, anti-forgery |
| SCR-AUTH-02 | /Account/Logout | Authenticated | US02 | POST logout button/confirmation optional |
| SCR-TCH-01 | /Teacher/Quizzes | Teacher | US03–04 | own Draft/Published items, status labels |
| SCR-TCH-02 | /Teacher/Quizzes/Create | Teacher | US04 | trimmed title, Save Draft |
| SCR-TCH-03 | /Teacher/Edit/{id} | Teacher | US05–06 | stem and A–D editor, correct key selector, Draft-only |
| SCR-TCH-04 | /Teacher/Publish/{id} | Teacher | US07 | validation summary, irreversible Publish action |
| SCR-TCH-05 | /Teacher/Results/{id} | Teacher | US12 | results table username/correct/total/pct |
| SCR-STU-01 | /Student/Quizzes | Student | US08 | Published-only list, empty state |
| SCR-STU-02 | /Student/Take/{id} | Student | US09 | question choices, Submit, anti-forgery |
| SCR-STU-03 | /Student/Result/{attemptId} (proposed route) | Student | US10–11 | score card and links to history |
| SCR-STU-04 | /Student/History | Student | US11 | latest first attempts, correct/total/score |
| SCR-SYS-01 | /Account/AccessDenied | Authenticated | US03 | 403 explanation without sensitive details |

The original report specifies route contracts in Table 3.3 and a **four-screen walkthrough** in Figure 8. Extra screen IDs above are **implementation breakdown** of those groups, not additional official report figures or UC.

## 4. Per-screen behavior and UX states
### Login
- Labels username, password; submit; generic invalid credentials message; signed-in user redirects to role dashboard.
- Password uses `<input type="password">`; no credentials in query/URL.
- Keyboard order, form validation summary and screen-reader labels.

### Teacher Quiz List and Create
- Show current Teacher's own quizzes; Draft/Published badges, title, date, count.
- Create title required after trim; `'Q'` valid; whitespace-only invalid with clear inline validation.
- Successful POST should Redirect to Editor/List (PRG) to avoid duplicate creation on refresh.

### Teacher MCQ Editor
- Question stem + four labeled inputs A–D; one radio for Correct Key. Draft-only edit/save.
- When Published, render read-only and **server** rejects modification, not merely disable button.
- Save transaction preserves consistency. Separate 'Add' (S2) vs 'Edit existing' (S5) acceptance.

### Publish
- Show irreversible warning; confirm POST guarded by antiforgery.
- Preview errors: quiz has 0 Questions; question missing options/key.
- Successful Publish shows Published badge, hides Edit and preserves lock on server.

### Student Catalog & Take
- Catalog only Published; empty state if none.
- Student does not receive `is_correct` field in HTML, hidden inputs, JS or JSON.
- Choices A–D semantic radio groups keyed by question. Preserve selections on validation errors.
- Submit only when authorized and Attempt In Progress; handle double click/concurrent submission.

### Result / History / Teacher Results
- Score with `correct_count/total_count` and percent (2 decimals). Graded badge.
- Student history sorted newest-first; Teacher results show **all attempts** not just best per Student.
- No interactive grading controls in results screens.

## 5. Status labels
| Entity | Status | Color recommendation | Editable |
|---|---|---|---|
| Quiz | Draft | Amber/neutral | Only owner Teacher |
| Quiz | Published | Green/positive | Read-only |
| Attempt | In Progress | Blue/info | Student before Submit |
| Attempt | Submitted | Amber/in process | Locked pending grading |
| Attempt | Graded | Green/success | Read-only |

Do not use color as the only status encoding. Always show text labels.

## 6. Validation and response contracts
- Validation error => same page, field-level error and summary; 0 write for invalid title.
- Unauthorized authenticated role => 403/AccessDenied. Anonymous => Login challenge.
- Unauthorized ownership => 403 or sanitized 404; no leaked quiz/attempt content.
- Not-found => 404 page; state conflict => explicit 'already published/submitted/graded' message.
- Avoid rendering raw SQLite exception text; map to localized friendly message.

## 7. Accessibility / responsive
- WCAG-minded labels and keyboard navigation, visible focus, error messages linked with input.
- Tables usable on mobile via responsive overflow and clear column headers.
- Form buttons distinct Primary Save/Submit vs destructive irreversible Publish; confirm irreversible steps.
- UTC stored timestamps; display localized consistently, not assumed server timezone.

## 8. Screen QA checklist
- Screen is protected by correct role; POST includes antiforgery token.
- ViewModel contains only allowed properties; Student never sees correct answer.
- Validation error has meaningful message, no partial DB write.
- Mobile viewport form/table readable and keyboard operable.
- Double submit/refresh does not duplicate writes.
- Empty/not-found/forbidden/loading/error states are present.
- Screenshot or Playwright trace attached to Story PR.
