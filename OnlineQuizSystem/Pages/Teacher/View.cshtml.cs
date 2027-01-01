using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Teacher;

[Authorize(Policy = QuizRoles.TeacherOnlyPolicy)]
public sealed class ViewModel : PageModel
{
    private readonly ITeacherQuizUiService _teacherQuizService;

    public ViewModel(ITeacherQuizUiService teacherQuizService)
    {
        _teacherQuizService = teacherQuizService;
    }

    public TeacherQuizDetail? Quiz { get; private set; }
    public bool IsPublished => string.Equals(Quiz?.Status, QuizStatusNames.Published, StringComparison.Ordinal);

    [TempData]
    public string? StatusMessage { get; set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var teacherId = User.GetUserId();
        if (teacherId is null)
        {
            return Forbid();
        }

        Quiz = await _teacherQuizService.GetTeacherQuizDetailAsync(teacherId.Value, id, cancellationToken);
        if (Quiz is null)
        {
            return NotFound();
        }

        return Page();
    }
}
