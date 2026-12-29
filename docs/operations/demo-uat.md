# Demo Script & PO User Acceptance Testing

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Demo stance
The source report's Figure 8 is a **four-screen design walkthrough** mapped to SQLite output, not proof that these Razor Pages are deployed. The scripts below specify what a real web demo must show before PO marks an Increment accepted.

## 2. Sprint 1 demo — R01/R03/R04, US01/03/04
1. Login as Teacher -> Teacher dashboard.
2. Create Draft `Week 1 Math Quiz` -> persist; create `Q` -> success.
3. Submit `   ` -> visible error and no new row.
4. Reload/reopen -> both Draft records remain.
5. Login as Student; direct POST Teacher/Create -> HTTP 403; DB row count stays unchanged.
6. Show actual tests/CI and PO acceptance, not Q legacy JSON alone.

## 3. Sprint 2 demo — US05/07
1. Add five 4-choice Questions; exactly one correct label each.
2. Attempt second correct key -> rejected.
3. Publish empty/incomplete Quiz -> rejected; Publish full Quiz -> Published.
4. Try to edit question or correct answer after Publish and revert to Draft -> rejected.

## 4. Sprint 3 demo — US02/08/09
1. Student login; catalog lists only Published, Draft hidden.
2. Start Published quiz, select five answers and Submit -> `Submitted` with five Answer rows.
3. Direct attempt on Draft -> blocked.
4. Show stub Seam/Contract Test output for Submitted payload; **do not falsely demo Grade as implemented in S3**.
5. Logout, access protected page again -> login challenge.

## 5. Sprint 4 demo — US10/11
1. Grade 4/5 -> 80.00%, Graded immutable.
2. Grade 5/5 -> 100.00%, 3/5 -> 60.00% in isolated fixture.
3. History newest-first: Attempt 2 100%, Attempt 1 80%.
4. Student A tries to open Student B history -> denied.

## 6. Sprint 5 demo — US06/12
1. Edit Question stem/choices/key in Draft -> success.
2. Edit same fields after Published -> rejection.
3. Teacher Results for Published quiz shows student1 80%, student1 100%, student2 60%.
4. Teacher B cannot view Teacher A results.
5. Run all S1–S4 regression + migration + backup parity and PO full UAT.

## 7. Acceptance record template
| Story | AC checked | Actual demo date | Test/CI link | PO decision | Follow-up |
|---|---|---|---|---|---|
| US01 | PENDING | PENDING | NOT RUN | PENDING |  |
| US02 | PENDING | PENDING | NOT RUN | PENDING |  |
| US03 | PENDING | PENDING | NOT RUN | PENDING |  |
| US04 | PENDING | PENDING | NOT RUN | PENDING |  |
| US05 | PENDING | PENDING | NOT RUN | PENDING |  |
| US06 | PENDING | PENDING | NOT RUN | PENDING |  |
| US07 | PENDING | PENDING | NOT RUN | PENDING |  |
| US08 | PENDING | PENDING | NOT RUN | PENDING |  |
| US09 | PENDING | PENDING | NOT RUN | PENDING |  |
| US10 | PENDING | PENDING | NOT RUN | PENDING |  |
| US11 | PENDING | PENDING | NOT RUN | PENDING |  |
| US12 | PENDING | PENDING | NOT RUN | PENDING |  |
