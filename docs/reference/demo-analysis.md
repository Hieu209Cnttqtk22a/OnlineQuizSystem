# Đối chiếu project mẫu RoomToRentRadar-dev2.zip với Online Quiz System

## 1. Mục đích tham khảo
Project mẫu cung cấp **cách tổ chức documentation** ở mức chuyên nghiệp, gồm `docs/prd.md`, `docs/business-analysis.md`, `docs/use-cases.md`, `docs/erd.md`, `docs/system-architecture.md`, `docs/ui-ux-spec.md`, `docs/adr/`, `AGENTS.md`, `.agents/GUARDRAILS.md`. Nó **không** phải codebase Online Quiz System, và không phải nguồn yêu cầu nghiệp vụ Group 07.

## 2. Những gì áp dụng
| Pattern từ project mẫu | Áp dụng cho Online Quiz System |
|---|---|
| PRD với goal/scope/backlog | 12 US, 5 Sprints, 48.0 PPS |
| Business rules stable IDs | `BR-AUTH`, `BR-QUIZ`, `BR-ATT`, `BR-GRADE`, `BR-RES` (ID đề xuất) |
| Use-case specs có alternate flow | 4 UC chính thức, map US01–US12 |
| ERD/constraints | 6 bảng, SQLite FK/UNIQUE/triggers, view |
| Architecture Decision Records | ADR-001..005, tương ứng ADR-01..05 trong báo cáo |
| Agent guidelines/guardrails | Clean/SOLID, giới hạn Sprint, có test/PR evidence |
| UI/UX spec | Razor Pages roles/route catalog và four-screen walkthrough |
| QA/test traceability | Q01–Q26 đã kiểm thử DB, web tests mới là kế hoạch |

## 3. Những thứ tuyệt đối KHÔNG copy
| Mẫu RoomToRentRadar | Online Quiz System |
|---|---|
| .NET MAUI mobile client | ASP.NET Core Razor Pages browser app |
| REST API/OpenAPI/Swagger | Không tạo REST API riêng |
| JWT + refresh token | Signed HttpOnly Cookie Authentication |
| Admin/Landlord/Student rental roles | Chỉ Teacher và Student |
| Bản đồ, địa điểm, thuê trọ, thanh toán, chat | Không thuộc US01–US12 |
| Offline cache/client database | SQLite server relational database |

## 4. Giới hạn của tài liệu tạo từ mẫu
Bộ hồ sơ hiện tại là **implementation documentation** của Online Quiz System, không phải mã nguồn ứng dụng đã chạy. Chỉ copy vào repository thật sau khi review quyết định .NET SDK và schema thực thi từ `verify_core.py`. Không dùng bằng chứng Q01–Q26 của báo cáo làm bằng chứng code ASP.NET đã được chạy.
