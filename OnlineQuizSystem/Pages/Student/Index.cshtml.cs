using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Student;

public sealed class IndexModel : PageModel
{
    public IActionResult OnGet() => Redirect(QuizAuthDefaults.StudentHomePath);
}
