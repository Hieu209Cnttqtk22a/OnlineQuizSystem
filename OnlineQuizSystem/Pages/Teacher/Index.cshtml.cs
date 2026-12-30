using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Teacher;

public sealed class IndexModel : PageModel
{
    public IActionResult OnGet() => Redirect(QuizAuthDefaults.TeacherHomePath);
}
