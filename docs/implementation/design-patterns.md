# Design Patterns / SOLID Implementation Conventions

> **Trạng thái:** Đặc tả triển khai / chưa xác nhận có ứng dụng web hoàn chỉnh. **Nguồn nghiệp vụ:** `Group7_Final_Report.docx` (27/12/2026). **Project mẫu tham khảo cách tổ chức docs:** `RoomToRentRadar-dev2.zip` (không sao chép chức năng).

## 1. Per-feature structure (illustrative)
```text
Application/Features/Quizzes/CreateDraft/
  CreateDraftCommand.cs
  CreateDraftResult.cs
  ICreateDraftQuizUseCase.cs
  CreateDraftQuizUseCase.cs
Domain/Entities/Quiz.cs
Infrastructure/Persistence/Repositories/EfQuizRepository.cs
Web/Pages/Teacher/Quizzes/Create.cshtml
Web/Pages/Teacher/Quizzes/Create.cshtml.cs
```
Names are **proposed**, not source files that already exist. Keep class count proportional to complexity; one small class/contract pair is fine when the interface has real benefit.

## 2. Application command contract
```csharp
public sealed record CreateDraftQuizCommand(string Title);
public sealed record CreateDraftQuizResult(long QuizId);
public interface ICreateDraftQuizUseCase
{
    Task<CreateDraftQuizResult> ExecuteAsync(
        CreateDraftQuizCommand request, CancellationToken ct);
}
```
- `teacherId` intentionally not in command input; determine via authenticated current user.
- Use application errors for unauthorized/validation/not-found/conflict. PageModel maps to HTTP and ModelState.
- Trim rule duplicated defensively in Application and SQLite CHECK.

## 3. Example thin PageModel (illustrative, not tested)
```csharp
[Authorize(Roles = "Teacher")]
public sealed class CreateModel : PageModel
{
    private readonly ICreateDraftQuizUseCase _create;
    public CreateModel(ICreateDraftQuizUseCase create) => _create = create;
    [BindProperty] public string Title { get; set; } = string.Empty;
    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        if (!ModelState.IsValid) return Page();
        var result = await _create.ExecuteAsync(new(Title), ct);
        return RedirectToPage("/Teacher/Edit", new { id = result.QuizId });
    }
}
```
Actual application should map `ValidationException` to ModelState, `Forbidden` to Forbid, `NotFound` to NotFound; the example only illustrates separation.

## 4. Transaction and aggregate rules
- Quiz aggregate protects Draft->Published and guards mutations. Question/Choice should not independently bypass Quiz's lifecycle.
- Attempt aggregate protects In Progress->Submitted->Graded.
- Service validates role/owner/foreign-key consistency. DB trigger remains secondary guard.
- For correct-key changes, avoid temporarily two `is_correct=1`; update within transaction in allowed order.

## 5. Grading rounding
- Report's SQL oracle: `ROUND(correct * 100.0 / total, 2)` and Python cross-check. C# should use `decimal` and explicit `Math.Round(score, 2, MidpointRounding.AwayFromZero)` **only after cross-checking** unusual denominators (Python default round uses different midpoint behavior); mark precise rounding as OPEN-08 until resolved.
- Example 4/5=80, 5/5=100, 3/5=60 is unambiguous and must pass.
- All score updates (correct_count, total_count, score_pct, graded_at, status) are atomic.

## 6. Failure model
| Type | Action | UI / HTTP |
|---|---|---|
| Validation | No DB write | ModelState field messages, 200 re-render/400 where appropriate |
| Forbidden | No protected data, no write | 403 for logged-in wrong role |
| NotFound | No leak | 404 |
| StateConflict | No mutation | 409 or explanatory Razor error + redirect |
| Persistence | Rollback, log technical error | Safe error view, do not expose SQL details |


## 7. Dependency Injection
- DI registers UseCases as scoped/transient appropriately; repositories as scoped; DbContext scoped.
- Web composition root calls Application and Infrastructure registration extension methods.
- No static shared DbContext/connection. Test with real temp SQLite.
