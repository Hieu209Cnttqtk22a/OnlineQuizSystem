using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Teacher;

[Authorize(Policy = QuizRoles.TeacherOnlyPolicy)]
public sealed class ResultsModel : PageModel
{
    private readonly ITeacherQuizUiService _teacherQuizService;

    public ResultsModel(ITeacherQuizUiService teacherQuizService)
    {
        _teacherQuizService = teacherQuizService;
    }

    public TeacherClassResultsData Data { get; private set; } = new(
        null,
        null,
        Array.Empty<TeacherPublishedQuizOption>(),
        Array.Empty<TeacherClassAttemptRow>(),
        null);

    public async Task<IActionResult> OnGetAsync(
        int? id,
        [FromQuery(Name = "quizId")] int? quizIdQuery,
        CancellationToken cancellationToken)
    {
        var teacherId = User.GetUserId();
        if (teacherId is null)
        {
            return Forbid();
        }

        if (!id.HasValue && quizIdQuery.HasValue && quizIdQuery.Value > 0)
        {
            return RedirectToPage("/Teacher/Results", new { id = quizIdQuery.Value });
        }

        var result = await _teacherQuizService.GetTeacherClassResultsAsync(
            teacherId.Value,
            id,
            cancellationToken);

        if (result is null)
        {
            return NotFound();
        }

        Data = result;
        return Page();
    }
}
