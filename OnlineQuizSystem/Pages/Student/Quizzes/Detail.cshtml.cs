using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Student.Quizzes;

[Authorize(Policy = QuizRoles.StudentOnlyPolicy)]
public sealed class DetailModel : PageModel
{
    private readonly IStudentQuizUiService _studentQuizService;

    public DetailModel(IStudentQuizUiService studentQuizService)
    {
        _studentQuizService = studentQuizService;
    }

    public StudentQuizDetail? Quiz { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var studentId = User.GetUserId();
        if (studentId is null)
        {
            return Forbid();
        }

        Quiz = await _studentQuizService.GetPublishedQuizDetailAsync(studentId.Value, id, cancellationToken);
        if (Quiz is null)
        {
            return NotFound();
        }

        return Page();
    }
}
