using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Teacher.Quizzes;

[Authorize(Policy = QuizRoles.TeacherOnlyPolicy)]
public sealed class IndexModel : PageModel
{
    private readonly ITeacherQuizUiService _teacherQuizService;

    public IndexModel(ITeacherQuizUiService teacherQuizService)
    {
        _teacherQuizService = teacherQuizService;
    }

    public TeacherDashboardData Dashboard { get; private set; } = new(
        Array.Empty<TeacherQuizSummaryItem>(), 0, 0, 0, 0);

    public string TeacherFirstName { get; private set; } = "Teacher";
    public string? StatusFilter { get; private set; }
    public string? SearchQuery { get; private set; }

    [TempData]
    public string? StatusMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(
        [FromQuery(Name = "status")] string? status,
        [FromQuery(Name = "q")] string? q,
        CancellationToken cancellationToken)
    {
        var teacherId = User.GetUserId();
        if (teacherId is null)
        {
            return Forbid();
        }

        StatusFilter = NormalizeStatusFilter(status);
        SearchQuery = q?.Trim();

        var displayName = User.GetDisplayName();
        TeacherFirstName = ExtractGreetingName(displayName);

        Dashboard = await _teacherQuizService.GetTeacherDashboardAsync(
            teacherId.Value,
            StatusFilter,
            SearchQuery,
            cancellationToken);

        return Page();
    }

    private static string ExtractGreetingName(string displayName)
    {
        var parts = displayName.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        foreach (var part in parts)
        {
            if (part.Equals("Dr.", StringComparison.OrdinalIgnoreCase)
                || part.Equals("Prof.", StringComparison.OrdinalIgnoreCase)
                || part.Equals("Mr.", StringComparison.OrdinalIgnoreCase)
                || part.Equals("Ms.", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            return part;
        }

        return parts.FirstOrDefault() ?? "Teacher";
    }

    private static string? NormalizeStatusFilter(string? status)
    {
        if (string.Equals(status, QuizStatusNames.Published, StringComparison.OrdinalIgnoreCase))
        {
            return QuizStatusNames.Published;
        }

        if (string.Equals(status, QuizStatusNames.Draft, StringComparison.OrdinalIgnoreCase))
        {
            return QuizStatusNames.Draft;
        }

        return null;
    }
}
