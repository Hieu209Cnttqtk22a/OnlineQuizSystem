# Traceability Matrix — US ↔ UC ↔ Sprint ↔ Data ↔ Tests

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. End-to-end links
| US | Sprint | UC | PPS | Tests | DB |
|---|---|---|---|---|---|
| US01 | S1 | UC1 | 3.5 | R01; Q01–Q03 (SQLite); HTTP integration: cookie/login | users |
| US02 | S3 | UC1 | 3.0 | Web integration: logout, challenge, no auth reuse (chưa có Q riêng) | Không ghi bảng nghiệp vụ |
| US03 | S1 | UC1 | 3.5 | TC04-05 / R03; Q03–Q04 DB; HTTP 403 web integration chưa có bằng chứng trong report | users, quizzes, attempts |
| US04 | S1 | UC2 | 4.0 | TC04-01..05 / R04; Q04–Q09 | quizzes |
| US05 | S2 | UC2 | 5.0 | TC05-01..02; Q11–Q12 | questions, choices, quizzes |
| US06 | S5 | UC2 | 4.5 | Q13; Q18–Q20; concurrency/ownership tests bổ sung | questions, choices, quizzes |
| US07 | S2 | UC2 | 4.5 | TC07-01..04; Q10,Q14,Q16,Q18–Q20 | quizzes, questions, choices |
| US08 | S3 | UC3 | 3.0 | TC08-01..02; Q15,Q17; web direct URL | quizzes, questions, choices (projection không có key) |
| US09 | S3 | UC3 | 5.0 | TC08-01..02; Q15,Q21–Q22; seam-contract test S3 | attempts, answers, quizzes, questions, choices |
| US10 | S4 | UC4 | 4.0 | TC10-01..04; Q21,Q23–Q24; independent grading cross-check | attempts, answers, questions, choices |
| US11 | S4 | UC4 | 4.0 | Q25; history authorization integration | v_attempt_summary + attempts, quizzes, users |
| US12 | S5 | UC4 | 4.0 | Q26; ownership test; reporting projection test | v_attempt_summary + quizzes, attempts, users |

## 2. NFR mapping
| NFR | US affected | Verification |
|---|---|---|
| NFR-01 Security | US01–04, US08–12 | WEB-01..07, WEB-13, Q02–Q04 |
| NFR-02 Integrity | US04–10 | Q05–Q24, WEB-09..11 |
| NFR-03 Accuracy | US10–12 | Q23,Q25,Q26 + independent grade oracle |
| NFR-04 Performance/Backup | US04–12 | CRUD local perf benchmark + backup parity |
| NFR-05 Usability | US01–12 UI flows | PO UAT + Playwright |
| NFR-06 Maintainability | All | Assembly dependency tests, xUnit, six-stage CI |

## 3. Release and capacity
| Sprint | Committed | PPS | Nominal cap | Spare |
|---|---|---|---|---|
| S1 | US01,US03,US04 | 11.0 | 11.0 | 0.0 |
| S2 | US05,US07 | 9.5 | 11.0 | 1.5 |
| S3 | US02,US08,US09 | 11.0 | 11.0 | 0.0 |
| S4 | US10,US11 | 8.0 | 11.0 | 3.0 |
| S5 | US06,US12 | 8.5 | 11.0 | 2.5 |

## 4. Evidence requirement for each PR
No row may be marked Done until the implementer records Source path(s), test IDs actually run, actual HTTP/DB results, CI run URL, PO acceptance decision and sprint/review reference. Use `templates/story-implementation.md`.
