using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages;

[AllowAnonymous]
public sealed class NotFoundModel : PageModel
{
    public bool IsSignedIn { get; private set; }
    public string ReturnPath { get; private set; } = QuizAuthDefaults.LoginPath;

    public void OnGet()
    {
        Response.StatusCode = StatusCodes.Status404NotFound;
        IsSignedIn = User.Identity?.IsAuthenticated == true && (User.IsTeacher() || User.IsStudent());
        ReturnPath = User.GetWorkspaceHomePath();
    }
}
