using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Student;

[Authorize(Policy = QuizRoles.StudentOnlyPolicy)]
public sealed class ResultModel : PageModel
{
    private readonly IStudentQuizUiService _studentQuizService;

    public ResultModel(IStudentQuizUiService studentQuizService)
    {
        _studentQuizService = studentQuizService;
    }

    public StudentAttemptResultItem? Result { get; private set; }

    public async Task<IActionResult> OnGetAsync(int attemptId, CancellationToken cancellationToken)
    {
        var studentId = User.GetUserId();
        if (studentId is null)
        {
            return Forbid();
        }

        Result = await _studentQuizService.GetStudentAttemptResultAsync(studentId.Value, attemptId, cancellationToken);
        if (Result is null)
        {
            return NotFound();
        }

        return Page();
    }
}
