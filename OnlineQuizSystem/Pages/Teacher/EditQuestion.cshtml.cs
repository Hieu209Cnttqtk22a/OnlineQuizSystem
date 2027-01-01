using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Teacher;

[Authorize(Policy = QuizRoles.TeacherOnlyPolicy)]
public sealed class EditQuestionModel : PageModel
{
    private readonly ITeacherQuizUiService _teacherQuizService;

    public EditQuestionModel(ITeacherQuizUiService teacherQuizService)
    {
        _teacherQuizService = teacherQuizService;
    }

    public TeacherQuestionEditContext? Context { get; private set; }
    public bool IsPublished => string.Equals(Context?.QuizStatus, QuizStatusNames.Published, StringComparison.Ordinal);

    [BindProperty]
    public EditQuestionInputModel Input { get; set; } = new();

    public string? ErrorMessage { get; private set; }

    public async Task<IActionResult> OnGetAsync(int id, int questionId, CancellationToken cancellationToken)
    {
        var teacherId = User.GetUserId();
        if (teacherId is null)
        {
            return Forbid();
        }

        Context = await _teacherQuizService.GetTeacherQuestionForEditAsync(
            teacherId.Value,
            id,
            questionId,
            cancellationToken);
        if (Context is null)
        {
            return NotFound();
        }

        PopulateInputFromQuestion(Context.Question);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id, int questionId, CancellationToken cancellationToken)
    {
        var teacherId = User.GetUserId();
        if (teacherId is null)
        {
            return Forbid();
        }

        Context = await _teacherQuizService.GetTeacherQuestionForEditAsync(
            teacherId.Value,
            id,
            questionId,
            cancellationToken);
        if (Context is null)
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

        var request = new UpdateDraftQuestionRequest(
            Input.Stem!.Trim(),
            Input.OptionA!.Trim(),
            Input.OptionB!.Trim(),
            Input.OptionC!.Trim(),
            Input.OptionD!.Trim(),
            Input.CorrectLabel!.Trim().ToUpperInvariant());

        var result = await _teacherQuizService.UpdateDraftQuestionAsync(
            teacherId.Value,
            id,
            questionId,
            request,
            cancellationToken);

        if (!result.Succeeded)
        {
            if (result.FailureKind == TeacherMutationFailureKind.NotFound)
            {
                return NotFound();
            }

            ErrorMessage = result.ErrorMessage ?? "Could not update question.";
            if (result.FailureKind == TeacherMutationFailureKind.Locked)
            {
                Context = await _teacherQuizService.GetTeacherQuestionForEditAsync(
                    teacherId.Value,
                    id,
                    questionId,
                    cancellationToken);
                Response.StatusCode = StatusCodes.Status409Conflict;
            }

            return Page();
        }

        TempData["StatusMessage"] = $"Question {Context.Question.QuestionNo} updated.";
        return RedirectToPage("/Teacher/Edit", new { id });
    }

    private void PopulateInputFromQuestion(TeacherQuestionItem question)
    {
        Input.Stem = question.Stem;
        Input.OptionA = question.Choices.FirstOrDefault(c => c.Label == "A")?.ChoiceText;
        Input.OptionB = question.Choices.FirstOrDefault(c => c.Label == "B")?.ChoiceText;
        Input.OptionC = question.Choices.FirstOrDefault(c => c.Label == "C")?.ChoiceText;
        Input.OptionD = question.Choices.FirstOrDefault(c => c.Label == "D")?.ChoiceText;
        Input.CorrectLabel = question.Choices.FirstOrDefault(c => c.IsCorrect)?.Label;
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

    public sealed class EditQuestionInputModel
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
