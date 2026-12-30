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
    private readonly ILogger<TakeModel> _logger;

    public TakeModel(IStudentQuizUiService studentQuizService, ILogger<TakeModel> logger)
    {
        _studentQuizService = studentQuizService;
        _logger = logger;
    }

    public StudentTakeSession? Session { get; private set; }
    public StudentSubmissionConfirmation? Confirmation { get; private set; }
    public string? ErrorMessage { get; private set; }

    [TempData]
    public string? GradingErrorMessage { get; set; }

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
            ErrorMessage = GradingErrorMessage;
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
            return await GradeAndRedirectAsync(studentId.Value, id, submitResult.AttemptId.Value, cancellationToken);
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

    public async Task<IActionResult> OnPostRetryGradeAsync(int id, CancellationToken cancellationToken)
    {
        var studentId = User.GetUserId();
        if (studentId is null)
        {
            return Forbid();
        }

        if (AttemptId <= 0)
        {
            return NotFound();
        }

        return await GradeAndRedirectAsync(studentId.Value, id, AttemptId, cancellationToken);
    }

    private async Task<IActionResult> GradeAndRedirectAsync(
        int studentId,
        int quizId,
        int attemptId,
        CancellationToken cancellationToken)
    {
        try
        {
            var gradeResult = await _studentQuizService.GradeSubmittedAttemptAsync(
                studentId,
                attemptId,
                cancellationToken);

            if (gradeResult.FailureKind == StudentAttemptFailureKind.NotFound)
            {
                return NotFound();
            }

            if (gradeResult.Succeeded)
            {
                return Redirect($"/Student/Result/{attemptId}");
            }

            GradingErrorMessage = gradeResult.ErrorMessage
                ?? "Your answers were saved, but grading could not complete right now. Please retry.";
            return RedirectToPage("/Student/Take", new { id = quizId, submittedAttemptId = attemptId });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Grading failed for AttemptId {AttemptId} on QuizId {QuizId}.", attemptId, quizId);
            GradingErrorMessage = "Your answers were saved safely, but grading encountered a temporary problem. Please retry.";
            return RedirectToPage("/Student/Take", new { id = quizId, submittedAttemptId = attemptId });
        }
    }
}
