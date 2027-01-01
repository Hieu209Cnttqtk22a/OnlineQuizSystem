using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Student;

[Authorize(Policy = QuizRoles.StudentOnlyPolicy)]
public sealed class HistoryModel : PageModel
{
    private readonly IStudentQuizUiService _studentQuizService;

    public HistoryModel(IStudentQuizUiService studentQuizService)
    {
        _studentQuizService = studentQuizService;
    }

    public IReadOnlyList<StudentAttemptResultItem> Attempts { get; private set; } = Array.Empty<StudentAttemptResultItem>();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var studentId = User.GetUserId();
        if (studentId is null)
        {
            return Forbid();
        }

        Attempts = await _studentQuizService.GetStudentAttemptHistoryAsync(studentId.Value, cancellationToken);
        return Page();
    }
}
