using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Teacher;

[Authorize(Policy = QuizRoles.TeacherOnlyPolicy)]
public sealed class EditModel : PageModel
{
    private readonly ITeacherQuizUiService _teacherQuizService;

    public EditModel(ITeacherQuizUiService teacherQuizService)
    {
        _teacherQuizService = teacherQuizService;
    }

    public TeacherQuizDetail? Quiz { get; private set; }
    public bool IsPublished => string.Equals(Quiz?.Status, QuizStatusNames.Published, StringComparison.Ordinal);

    [BindProperty]
    public AddMcqInputModel Input { get; set; } = new();

    public string? ErrorMessage { get; private set; }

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

    public async Task<IActionResult> OnPostAsync(int id, CancellationToken cancellationToken)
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

        if (IsPublished)
        {
            ErrorMessage = "Published quizzes and their answer keys are permanently locked.";
            Response.StatusCode = StatusCodes.Status409Conflict;
            return Page();
        }

        ValidateInput();
        if (!ModelState.IsValid)
        {
            ErrorMessage = "Enter a question prompt, fill in all four options (A–D), and select one correct answer.";
            return Page();
        }

        var request = new AddMcqQuestionRequest(
            Input.Stem!.Trim(),
            Input.OptionA!.Trim(),
            Input.OptionB!.Trim(),
            Input.OptionC!.Trim(),
            Input.OptionD!.Trim(),
            Input.CorrectLabel!.Trim().ToUpperInvariant());

        var result = await _teacherQuizService.AddMcqQuestionAsync(teacherId.Value, id, request, cancellationToken);

        if (!result.Succeeded)
        {
            if (result.FailureKind == TeacherMutationFailureKind.NotFound)
            {
                return NotFound();
            }

            ErrorMessage = result.ErrorMessage ?? "Could not add question.";
            if (result.FailureKind == TeacherMutationFailureKind.Locked)
            {
                Quiz = await _teacherQuizService.GetTeacherQuizDetailAsync(teacherId.Value, id, cancellationToken);
                Response.StatusCode = StatusCodes.Status409Conflict;
            }

            return Page();
        }

        TempData["StatusMessage"] = "Question added to draft quiz.";
        return RedirectToPage("/Teacher/Edit", new { id });
    }

    private void ValidateInput()
    {
        if (string.IsNullOrWhiteSpace(Input.Stem))
        {
            ModelState.AddModelError("Input.Stem", "Question prompt is required.");
        }

        if (string.IsNullOrWhiteSpace(Input.OptionA))
        {
            ModelState.AddModelError("Input.OptionA", "Option A is required.");
        }

        if (string.IsNullOrWhiteSpace(Input.OptionB))
        {
            ModelState.AddModelError("Input.OptionB", "Option B is required.");
        }

        if (string.IsNullOrWhiteSpace(Input.OptionC))
        {
            ModelState.AddModelError("Input.OptionC", "Option C is required.");
        }

        if (string.IsNullOrWhiteSpace(Input.OptionD))
        {
            ModelState.AddModelError("Input.OptionD", "Option D is required.");
        }

        var label = Input.CorrectLabel?.Trim().ToUpperInvariant();
        if (label is not ("A" or "B" or "C" or "D"))
        {
            ModelState.AddModelError("Input.CorrectLabel", "Select one correct answer (A, B, C, or D).");
        }
    }

    public sealed class AddMcqInputModel
    {
        [StringLength(1000)]
        public string? Stem { get; set; }

        [StringLength(400)]
        public string? OptionA { get; set; }

        [StringLength(400)]
        public string? OptionB { get; set; }

        [StringLength(400)]
        public string? OptionC { get; set; }

        [StringLength(400)]
        public string? OptionD { get; set; }

        public string? CorrectLabel { get; set; }
    }
}
