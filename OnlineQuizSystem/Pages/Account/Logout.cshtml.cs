using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Account;

[AllowAnonymous]
public sealed class LogoutModel : PageModel
{
    public IActionResult OnGet()
    {
        if (User.Identity?.IsAuthenticated == true && (User.IsTeacher() || User.IsStudent()))
        {
            return LocalRedirect(User.GetWorkspaceHomePath());
        }

        return RedirectToPage("/Account/Login");
    }

    public async Task<IActionResult> OnPostAsync()
    {
        if (User.Identity?.IsAuthenticated == true)
        {
            await HttpContext.SignOutAsync(QuizAuthDefaults.CookieScheme);
        }

        return RedirectToPage("/Account/Login");
    }
}
