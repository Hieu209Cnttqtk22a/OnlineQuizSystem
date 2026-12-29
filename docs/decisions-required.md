# Decision Register — Unresolved Requirements vs Implementation Defaults

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## Decision principle
The final report is authoritative. The following areas are **gaps**, not defects automatically solved by an AI agent. Default recommendation appears for engineering discussion; only PO approval makes it binding. Until then, implement minimal behavior that does not contradict the report and preserve testable data integrity.

| ID | Question / gap | Confirmed baseline | Recommended default (pending PO) |
|---|---|---|---|
| OPEN-01 | Version of .NET | Report .NET 8 / EF Core 8 | Consider .NET 10 LTS + EF Core 10 and update ADR/report; do not silently change |
| OPEN-02 | Must answer every question before Submit? | 5 answers in example; no explicit universal policy | Unanswered counts incorrect (total all Questions), if PO approves |
| OPEN-03 | How many attempts? | At least 2 attempts/student demonstrated | Allow multiple Graded Attempts; no fixed numeric limit without policy |
| OPEN-04 | Concurrent In Progress attempts? | Not specified | Enforce deterministic start/resume strategy with duplicate prevention |
| OPEN-05 | Are quiz titles editable? | US06 only Question/Choices/key | Do not implement title editing |
| OPEN-06 | Delete Question/Quiz/Attempt? | Not in 12 US | Do not expose delete UI |
| OPEN-07 | User registration/reset? | Seeded/registered accounts mentioned; no standalone US | Seed demo identities; no public signup |
| OPEN-08 | Domain rounding strategy | SQL ROUND(...,2), Python round in verified harness | Document explicit C# rounding and cross-check 0% drift |
| OPEN-09 | Page for result after grading | Figure 8 shows score but route not fixed | Propose /Student/Result/{attemptId} scoped by owner |
| OPEN-10 | Cookie expiration/lifetime | Secure Cookie specified, duration not given | Select 2h timeout after team review; security defaults |
| OPEN-11 | HTTP unauthorized ownership response | Role bypass 403 specified | 403 or sanitized 404 consistently; do not leak resource |
| OPEN-12 | Policy when submitted but grading fails | US09 Submit then US10 Grade | Persist Submitted safely, allow controlled grading retry |
| OPEN-13 | Full list and names of nine triggers | Report says 9, excerpts show subset | Obtain verify_core.py actual schema and run Q suite before claiming exact migration equivalence |
| OPEN-14 | Timezone display | Timestamps in DB, no exact display timezone rule | Store UTC, display local for authenticated UI |

## Required workflow
A) Document issue -> B) PO answers -> C) adjust AC/BR + tests -> D) if architecture changed, add/supersede ADR -> E) update Sprint backlog/PR. Decisions that affect scope require CR and may change PPS.
