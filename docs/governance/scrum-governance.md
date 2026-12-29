# Scrum Execution, Team Agreement & Review Governance

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Team and capacity (source report)
| Role | Member | Weekly time | Responsibility |
|---|---|---|---|
| Product Owner | Trịnh Xuân Thiện | 4h | Vision/ROI/priority/AC/change requests/UAT |
| Lead Developer | Nguyễn Minh Hiếu | 12h | Architecture, C#/SQLite, tests, CI and engineering evidence |
| Scrum Master | Hoàng Khôi Nguyên | 4h | Sprint facilitation, RAID, WA, impediments, retrospective |

Team total 20h/week, 40h/two-week sprint; Dev cap 24h/sprint. Sprint 1 baseline tasks total 21h Dev work +3h buffer.

## 2. Scrum events
| Event | Cadence | Outcome |
|---|---|---|
| Sprint Planning | Start of each 2-week Sprint, ~60 min | Goal, story forecast <=11 PPS, task <=4h |
| Tue/Fri Sync + RAG | 15min + 3-line async | Done / dev hours used of 24 / blockers |
| Pre-Story Readiness | 15min before each US implementation | Lock edge-case AC, fixtures, dependencies |
| Review & UAT | Friday end of Sprint, ~45min | PO Accept/Fix, evidence review |
| Retrospective | Friday end of Sprint, ~30min | Keep/Problem/Try + 1–2 actions |


## 3. Working Agreements WA-1..WA-6
| WA | Binding rule | Evidence |
|---|---|---|
| WA-1 | Tue/Fri sync; async response within <=24h | RAG log and response times |
| WA-2 | 24h Dev cap; same-day Yellow Flag if >20% overrun or >4h blocked | task progress + Yellow Flag |
| WA-3 | Reviews cite AC/test/line not blame person | PR review comments |
| WA-4 | PO clarifies AC <=48h; major changes 3-way consensus | AC decision log |
| WA-5 | No Done unless tests and PO UAT pass | DoD/test/PO evidence |
| WA-6 | Psychological safety, new scope only via CR | CR register + retrospective |


## 4. Session 11 Retrospective and GROW
- WA-5 followed; WA-1, WA-3, WA-6 partially met; WA-2 and WA-4 gaps.
- Problem P1: silent >4h debugging; Action A1: <=4h tasks, same-day Yellow Flag, Tue/Fri 3-line RAG.
- Problem P2: unclear US04 title + stack/DoD ratification; Action A2: Pre-Story huddle, PO <=48h AC SLA.
- Problem P3: closed SM status questions hurt trust; switch to blame-free GROW coaching.
- GROW commitment 8.5/10; result check pending at first Sprint Review in source report.

## 5. Status honesty
Q01–Q26 are passed in historical SQLite verification. **Sprint 1 has not started in source report**; first real in-Sprint RAG/Review/Done must be recorded later. Do not fabricate actual Sprint dates, velocity, PR, commit SHA or CI logs.
