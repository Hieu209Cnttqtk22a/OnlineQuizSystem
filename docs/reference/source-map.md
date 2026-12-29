# Source Attribution & Evidence/Status Map

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Exact uploaded sources
- **Authoritative project report:** `Group7_Final_Report.docx`, 75 pages, 27 Dec 2026, Group 07, ICTU.
- **Style/example repository:** `RoomToRentRadar-dev2.zip`, RoomToRentRadar Group 2, with `docs/prd.md`, `docs/business-analysis.md`, `docs/use-cases.md`, `docs/erd.md`, `docs/system-architecture.md`, `docs/ui-ux-spec.md`, `docs/adr/`, `AGENTS.md`, `.agents/GUARDRAILS.md`. Only its organization pattern informs these docs.

## 2. Report anchors
| Report location | Grounded facts | Files using it |
|---|---|---|
| Ch.1 §§1.2–1.5 pp17–23 | Goals, scope exclusions, 8M cost, 45.45% ROI | prd, governance |
| Ch.2 §§2.3–2.5 pp25–29 | 12 US and 4 UC; actor mapping; 6 NFR | user-stories, use-cases, prd |
| Ch.3 §§3.1–3.5 pp30–40 | 3-ring, Razor monolith, 6 tables, state/SQL view, 5 ADR | architecture, ERD, UI, ADR |
| Ch.4 §§4.1–4.9 pp41–55 | 5 Sprints/48 PPS, T-001..013, WA, RAID/CR, GROW | sprints, governance |
| Ch.5 §§5.1–5.4 pp56–60 | verified vs planned, module map, SQL/Python grading | architecture, quality, implementation |
| Ch.6 §§6.1–6.5 pp61–66 | test matrix, Q26, backup, DoD14, S1 Review pending | test plan, cases, DoD, demo |
| Ch.7 pp67–69 | conclusion / planned deployment/rollback | operations |
| App.C pp72–74 | Q01–Q26 exact assertions, recorded PASS in SQLite | quality/test-cases |
| App.D pp74–75 | AI disclosure, revision/signoff | AGENTS / quality |


## 3. Status caution
- VERIFIED historically: SQLite 3.55.0 relational core/26 assertions; SQL/Python grading; one-run online backup/restore row parity.
- SPECIFIED only: Razor .NET8 UI, EF Core provider mapping/migrations, xUnit/Playwright browser runs, GitHub Actions pipeline, web deployment.
- PLANNED only: 5 full Sprints, PO UAT on web, release v1.0 MVP, new PR/CI evidence.

## 4. Design adaptations explicitly NOT from RoomToRentRadar
- Do not import MAUI, REST OpenAPI, JWT/refresh, SSO, external maps, payments, notification systems, chat or Admin.
- Do import good documentation habits: stable US/BR/ADR IDs; source-of-truth discipline; guardrails; traceability; security/concurrency negative tests; clear distinction between planned and implemented.
