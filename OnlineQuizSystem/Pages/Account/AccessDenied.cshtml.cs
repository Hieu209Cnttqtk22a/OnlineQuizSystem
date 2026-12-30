using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Account;

[AllowAnonymous]
public sealed class AccessDeniedModel : PageModel
{
    public bool IsSignedIn { get; private set; }
    public string ReturnWorkspacePath { get; private set; } = QuizAuthDefaults.LoginPath;

    public void OnGet()
    {
        Response.StatusCode = StatusCodes.Status403Forbidden;
        IsSignedIn = User.Identity?.IsAuthenticated == true && (User.IsTeacher() || User.IsStudent());
        ReturnWorkspacePath = User.GetWorkspaceHomePath();
    }
}
