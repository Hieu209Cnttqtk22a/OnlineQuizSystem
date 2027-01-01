using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Teacher;

[Authorize(Policy = QuizRoles.TeacherOnlyPolicy)]
public sealed class PublishModel : PageModel
{
    private readonly ITeacherQuizUiService _teacherQuizService;

    public PublishModel(ITeacherQuizUiService teacherQuizService)
    {
        _teacherQuizService = teacherQuizService;
    }

    public TeacherQuizDetail? Quiz { get; private set; }
    public bool IsPublished => string.Equals(Quiz?.Status, QuizStatusNames.Published, StringComparison.Ordinal);
    public bool CanPublish { get; private set; }
    public IReadOnlyList<string> ValidationIssues { get; private set; } = Array.Empty<string>();
    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, CancellationToken cancellationToken)
    {
        var teacherId = User.GetUserId();
        if (teacherId is null)
        {
            return Forbid();
        }

        var readiness = await _teacherQuizService.GetPublishReadinessAsync(teacherId.Value, id, cancellationToken);
        if (readiness is null)
        {
            return NotFound();
        }

        ApplyReadiness(readiness);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
    {
        var teacherId = User.GetUserId();
        if (teacherId is null)
        {
            return Forbid();
        }

        var publishResult = await _teacherQuizService.PublishQuizAsync(teacherId.Value, id, cancellationToken);

        if (publishResult.FailureKind == TeacherMutationFailureKind.NotFound)
        {
            return NotFound();
        }

        if (publishResult.Succeeded)
        {
            TempData["StatusMessage"] = "Quiz published and permanently locked.";
            return RedirectToPage("/Teacher/View", new { id });
        }

        var readiness = await _teacherQuizService.GetPublishReadinessAsync(teacherId.Value, id, cancellationToken);
        if (readiness is null)
        {
            return NotFound();
        }

        ApplyReadiness(readiness);
        if (publishResult.ValidationIssues.Count > 0)
        {
            ValidationIssues = publishResult.ValidationIssues;
        }
        else
        {
            ErrorMessage = publishResult.ErrorMessage;
        }

        if (publishResult.FailureKind == TeacherMutationFailureKind.Locked)
        {
            Response.StatusCode = StatusCodes.Status409Conflict;
        }

        return Page();
    }

    private void ApplyReadiness(PublishReadinessResult readiness)
    {
        Quiz = readiness.Quiz;
        CanPublish = readiness.CanPublish;
        ValidationIssues = readiness.ValidationIssues;
    }
}
