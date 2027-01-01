using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Student;

[Authorize(Policy = QuizRoles.StudentOnlyPolicy)]
public sealed class TakeModel : PageModel
{
    private readonly IStudentQuizUiService _studentQuizService;

    public TakeModel(IStudentQuizUiService studentQuizService)
    {
        _studentQuizService = studentQuizService;
    }

    public StudentTakeSession? Session { get; private set; }
    public StudentSubmissionConfirmation? Confirmation { get; private set; }
    public string? ErrorMessage { get; private set; }

    [BindProperty]
    public int AttemptId { get; set; }

    [BindProperty]
    public Dictionary<int, int> Answers { get; set; } = [];

    public Dictionary<int, int> SelectedAnswers { get; private set; } = [];

    public async Task<IActionResult> OnGetAsync(
        int id,
        [FromQuery] int? submittedAttemptId,
        CancellationToken cancellationToken)
    {
        var studentId = User.GetUserId();
        if (studentId is null)
        {
            return Forbid();
        }

        if (submittedAttemptId.HasValue)
        {
            var confirmation = await _studentQuizService.GetSubmittedConfirmationAsync(
                studentId.Value,
                submittedAttemptId.Value,
                cancellationToken);
            if (confirmation is null || confirmation.QuizId != id)
            {
                return NotFound();
            }

            Confirmation = confirmation;
            return Page();
        }

        Session = await _studentQuizService.GetTakeSessionAsync(studentId.Value, id, cancellationToken);
        if (Session is null)
        {
            return NotFound();
        }

        if (Session.ActiveAttemptId.HasValue)
        {
            AttemptId = Session.ActiveAttemptId.Value;
            SelectedAnswers = new Dictionary<int, int>(Session.SavedAnswers);
        }

        return Page();
    }

    public async Task<IActionResult> OnPostStartAsync(int id, CancellationToken cancellationToken)
    {
        var studentId = User.GetUserId();
        if (studentId is null)
        {
            return Forbid();
        }

        var result = await _studentQuizService.StartOrResumeAttemptAsync(
            studentId.Value,
            User.GetUsername(),
            User.GetDisplayName(),
            id,
            cancellationToken);

        if (!result.Succeeded)
        {
            return NotFound();
        }

        return RedirectToPage("/Student/Take", new { id });
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var studentId = User.GetUserId();
        if (studentId is null)
        {
            return Forbid();
        }

        var submittedAnswers = Answers ?? [];

        var submitResult = await _studentQuizService.SubmitAttemptAsync(
            studentId.Value,
            id,
            AttemptId,
            submittedAnswers,
            cancellationToken);

        if (submitResult.FailureKind == StudentAttemptFailureKind.NotFound)
        {
            return NotFound();
        }

        if (submitResult.Succeeded && submitResult.AttemptId.HasValue)
        {
            return RedirectToPage("/Student/Take", new { id, submittedAttemptId = submitResult.AttemptId.Value });
        }

        Session = await _studentQuizService.GetTakeSessionAsync(studentId.Value, id, cancellationToken);
        if (Session is null)
        {
            return NotFound();
        }

        SelectedAnswers = new Dictionary<int, int>(submittedAnswers);
        ErrorMessage = submitResult.ErrorMessage ?? "Could not submit your answers.";

        if (submitResult.FailureKind == StudentAttemptFailureKind.Conflict)
        {
            Response.StatusCode = StatusCodes.Status409Conflict;
        }

        return Page();
    }
}
