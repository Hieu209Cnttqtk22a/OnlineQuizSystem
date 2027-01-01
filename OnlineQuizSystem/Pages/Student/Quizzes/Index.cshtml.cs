using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Student.Quizzes;

[Authorize(Policy = QuizRoles.StudentOnlyPolicy)]
public sealed class IndexModel : PageModel
{
    private readonly IStudentQuizUiService _studentQuizService;

    public IndexModel(IStudentQuizUiService studentQuizService)
    {
        _studentQuizService = studentQuizService;
    }

    public IReadOnlyList<StudentQuizCatalogItem> Quizzes { get; private set; } = Array.Empty<StudentQuizCatalogItem>();

    public async Task<IActionResult> OnGetAsync(CancellationToken cancellationToken)
    {
        var studentId = User.GetUserId();
        if (studentId is null)
        {
            return Forbid();
        }

        Quizzes = await _studentQuizService.GetPublishedCatalogAsync(studentId.Value, cancellationToken);
        return Page();
    }
}
