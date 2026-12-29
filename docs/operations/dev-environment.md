# Developer Environment & Local Setup Runbook

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Intended stack
ASP.NET Core Razor Pages, C#, EF Core SQLite, SQLite 3.55.0 verified report schema, Bootstrap 5, xUnit, Playwright planned. .NET 8/EF Core 8 matches report; alternative .NET 10 LTS is OPEN-01 pending team ratification. No Web API controllers/Swagger/JWT.

## 2. Prerequisites
- .NET SDK matching chosen TargetFramework; confirm `dotnet --info`.
- Git, SQLite tools optionally, editor supporting Razor/C# and NuGet.
- SDK versions and package versions must be pinned in project and CI after decision.
- Linux/Windows/Mac may differ in SQLite native version; test actual SQL feature compatibility, don't assume SQLite=3.55.0 on every computer.

## 3. Skeleton commands (ONLY after creating actual source repo)
```bash
dotnet new sln -n OnlineQuizSystem
dotnet new classlib -n OnlineQuiz.Domain -o src/OnlineQuiz.Domain
dotnet new classlib -n OnlineQuiz.Application -o src/OnlineQuiz.Application
dotnet new classlib -n OnlineQuiz.Infrastructure -o src/OnlineQuiz.Infrastructure
dotnet new webapp -n OnlineQuiz.Web -o src/OnlineQuiz.Web
# Add project references in accordance with system-architecture.md
# Install EF Core SQLite/Microsoft.EntityFrameworkCore.Design matching chosen SDK
# Add xUnit test projects and real SQLite integration harness
```
These are scaffold suggestions, not commands already executed. Confirm SDK target and package versions first.

## 4. Startup and DI checklist
- Configure DbContext and Sqlite connection string from config/env; do not check secrets into Git.
- Configure Cookie scheme, login/logout paths, Authorization policies and HTTPS.
- `UseAuthentication()` before `UseAuthorization()`; map Razor Pages; enforce antiforgery.
- Apply migrations and verify all 6 tables, partial unique index, triggers and view exist.
- Seed Teacher/Student demo accounts using test-only documented credentials; never ship default demo passwords publicly.
- Verify foreign_keys=ON for actual connections.

## 5. Local commands after implementation
```bash
dotnet restore OnlineQuizSystem.sln
dotnet build OnlineQuizSystem.sln -c Release
dotnet test OnlineQuizSystem.sln -c Release
dotnet run --project src/OnlineQuiz.Web
```
Command results are **NOT RUN** until source projects exist. Do not say SQLite historical 26/26 is .NET tests PASS.

## 6. Smoke verification
- Teacher signs in, creates `Week 1 Math Quiz` & `Q`; blank fails.
- Student cannot POST Teacher Create.
- Teacher adds five MCQ and publishes; mutation blocked.
- Student Published-only catalog, attempts and submits; S3 seam contract.
- S4 grade 4/5=80%; history prior attempts.
- S5 edit Draft and Teacher result list >=2 students.

## 7. Troubleshooting
- `no such table` => migrations not applied / wrong sqlite file.
- unexpected FK success => check PRAGMA foreign_keys per connection.
- missing trigger => migration SQL not applied or mapped wrong DB.
- cookie login loops => scheme mismatch, HTTPS/Secure flag mismatch, DataProtection key issue.
- antiforgery 400 => missing form token or invalid cookie; don't disable globally.
- 403 vs redirect confusion => anonymous challenge vs authenticated forbidden.
