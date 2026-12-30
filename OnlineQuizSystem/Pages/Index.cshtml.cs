using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages;

[AllowAnonymous]
public sealed class IndexModel : PageModel
{
    public bool IsSignedIn { get; private set; }
    public string RoleName { get; private set; } = string.Empty;
    public string WorkspacePath { get; private set; } = QuizAuthDefaults.LoginPath;

    public void OnGet()
    {
        IsSignedIn = User.Identity?.IsAuthenticated == true && (User.IsTeacher() || User.IsStudent());
        RoleName = User.GetRole();
        WorkspacePath = User.GetWorkspaceHomePath();
    }
}
