using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Teacher.Quizzes;

[Authorize(Policy = QuizRoles.TeacherOnlyPolicy)]
public sealed class CreateModel : PageModel
{
    private readonly ITeacherQuizUiService _teacherQuizService;

    public CreateModel(ITeacherQuizUiService teacherQuizService)
    {
        _teacherQuizService = teacherQuizService;
    }

    [BindProperty]
    public CreateQuizInputModel Input { get; set; } = new();

    public string? ErrorMessage { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        var teacherId = User.GetUserId();
        if (teacherId is null)
        {
            return Forbid();
        }

        var trimmedTitle = Input.Title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length < 1)
        {
            ModelState.AddModelError("Input.Title", "Enter a quiz title.");
            ErrorMessage = "Enter a quiz title.";
            return Page();
        }

        if (!ModelState.IsValid)
        {
            ErrorMessage = "Please correct the highlighted fields.";
            return Page();
        }

        var result = await _teacherQuizService.CreateDraftQuizAsync(
            teacherId.Value,
            trimmedTitle,
            cancellationToken);

        if (!result.Succeeded || result.QuizId is null)
        {
            ErrorMessage = result.ErrorMessage ?? "Could not create the draft quiz.";
            ModelState.AddModelError("Input.Title", ErrorMessage);
            return Page();
        }

        TempData["StatusMessage"] = $"Draft quiz \"{trimmedTitle}\" created.";
        return RedirectToPage("/Teacher/Edit", new { id = result.QuizId.Value });
    }

    public sealed class CreateQuizInputModel
    {
        [StringLength(120, ErrorMessage = "Quiz title must be 120 characters or fewer.")]
        public string? Title { get; set; }
    }
}
