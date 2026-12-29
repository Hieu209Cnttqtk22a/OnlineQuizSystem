# Risk / RAID / Change Control / Decisions

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Risk register (source baseline)
| ID | Risk | P | I | Score | Mitigation |
|---|---|---|---|---|---|
| R-01 | Single Developer overrun | 4 | 5 | 20 | 24h cap; tasks<=4h; Yellow Flags, RAG |
| R-02 | Scope creep | 3 | 5 | 15 | PO CR controls; exclude AI/proctoring/LMS |
| R-03 | S3 submit / S4 grading mismatch | 3 | 4 | 12 | Stubbed Seam Contract Test in S3 |
| R-04 | Published key mutation | 3 | 5 | 15 | ADR-004 DB triggers + service guard |
| R-05 | Ambiguous AC | 3 | 3 | 9 | PO 48h SLA + 15-minute huddle |
| R-06 | Student direct bypass | 2 | 5 | 10 | Server role and DB trigger, HTTP tests |


## 2. RAID baseline
- Assumptions: A-01 10 pilot teachers, 2 h saved per teacher/month; A-02 provisional velocity 11 PPS/Sprint; A-03 modern browsers.
- Impediments: I-01 silent setup troubles (in progress), I-02 US04 title ambiguity (closed via D-05); IMP-03 stack/DoD ratification closed; IMP-04 closed-status questioning in progress.
- Decisions: D-01 select PA-01 (4.65 weighted, ROI +45.45 base); D-02 Razor+EF+SQLite monolith; D-03 5 Sprint horizontal slicing + seam; D-04 Published lock; D-05 title trimmed>=1.

## 3. Change Requests from report
| CR | Requested | Decision | Estimated PPS effect |
|---|---|---|---|
| CR-01 | US04 title clarification + S3 stub seam | Approved | 0.0 |
| CR-02 | AI question generation and essay feedback | Rejected / Post-MVP | +12.0 estimated |
| CR-03 | Webcam/face recognition proctoring | Rejected / Post-MVP | +10.0 estimated |
| CR-04 | Native Android/iOS + ICTU LMS sync | Rejected / Post-MVP | +18.0 estimated |

The estimates CR02–04 are rough forecasts, not re-estimated Session 5 PPS.

## 4. Decision and issue template
```text
ID / Created / Owner / Related US+UC+ADR+BR / Current baseline
Proposed change / Motivation / Security & data impact / PPS and schedule impact
Options / PO decision / Date / Tests to update / Docs to update
```

## 5. Pending decisions
See [decisions-required.md](../decisions-required.md). Do not silently turn an unapproved suggestion into a User Story.
