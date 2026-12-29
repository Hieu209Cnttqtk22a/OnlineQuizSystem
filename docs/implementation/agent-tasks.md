# Agent Task Handoff / Review Protocol

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Machine-readable task brief (human-approved)
```yaml
project: Online Quiz System
sprint: S1
story: US04
uc: UC2
scope:
  - Domain Quiz Draft invariant
  - Application CreateDraftQuizUseCase
  - Infrastructure EF Core quizzes mapping/CHECK
  - Razor Teacher Create form
  - unit, SQLite and Web security tests
out_of_scope:
  - REST API
  - JWT
  - registration
  - Publish (US07 S2)
acceptance:
  - TC04-01 normal title passes
  - TC04-02 Q passes
  - TC04-03 whitespace fails with zero writes
  - TC04-04 reload persists
  - TC04-05 Student POST rejected by server
status: todo
```
Use one task per story or <=4h microtask, but never treat agent response as evidence before commands are run and PO reviews.

## 2. Agent delivery contract
- [ ] Restate touched US/UC/BR IDs and scope without unrelated features
- [ ] Describe Domain/Application/Infrastructure/Web changes
- [ ] Describe schema/migration/index/trigger impact
- [ ] Show tests actually executed and outcomes, including negative cases
- [ ] Show compilation status and architecture-boundary result
- [ ] Show actual branch/PR/commit/CI if created; otherwise NOT CREATED
- [ ] Record unresolved decisions, known risks, UI/UAT pending
- [ ] Do not set Done automatically

## 3. Suggested reviewer sequence
1. Functional reviewer reads US AC vs changed Razor flow.
2. Security reviewer checks role + owner + CSRF and answer-key exposure.
3. Data reviewer checks migration real SQLite and triggers.
4. QA checks positive/negative regression and actual output.
5. PO signs off last. Multiple human or AI review passes may be added as a team policy, but do not claim any have run in this documentation-only project.
