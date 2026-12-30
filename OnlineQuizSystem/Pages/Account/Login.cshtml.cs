using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Services.InMemory;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Pages.Account;

[AllowAnonymous]
public sealed class LoginModel : PageModel
{
    private readonly IAuthUiGateway _authGateway;
    private readonly IWebHostEnvironment _environment;

    public LoginModel(IAuthUiGateway authGateway, IWebHostEnvironment environment)
    {
        _authGateway = authGateway;
        _environment = environment;
    }

    [BindProperty]
    public LoginInputModel Input { get; set; } = new();

    public string? ErrorMessage { get; private set; }
    public bool ShowDevelopmentDemoAccounts { get; private set; }
    public IReadOnlyList<AuthUiDemoHint> DemoAccounts { get; private set; } = Array.Empty<AuthUiDemoHint>();
    public string DevelopmentDemoPassword { get; private set; } = string.Empty;

    public IActionResult OnGet(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true && (User.IsTeacher() || User.IsStudent()))
        {
            return LocalRedirect(User.GetWorkspaceHomePath());
        }

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
        {
            Input.ReturnUrl = returnUrl;
        }

        PopulateDemoHints();
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        PopulateDemoHints();

        if (!ModelState.IsValid)
        {
            ErrorMessage = "Please enter both your username and password.";
            Input.Password = string.Empty;
            return Page();
        }

        var result = await _authGateway.VerifyCredentialsAsync(
            Input.Username,
            Input.Password,
            cancellationToken);

        if (!result.Succeeded || result.Account is null)
        {
            ErrorMessage = result.ErrorMessage ?? "The username or password is incorrect.";
            Input.Password = string.Empty;
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, result.Account.UserId.ToString()),
            new(ClaimTypes.Name, result.Account.Username),
            new("full_name", result.Account.FullName),
            new(ClaimTypes.Role, result.Account.Role)
        };

        var identity = new ClaimsIdentity(claims, QuizAuthDefaults.CookieScheme);
        var principal = new ClaimsPrincipal(identity);
        var authProperties = new AuthenticationProperties
        {
            IsPersistent = false,
            IssuedUtc = DateTimeOffset.UtcNow,
            ExpiresUtc = DateTimeOffset.UtcNow.Add(QuizAuthDefaults.CookieLifetime)
        };

        await HttpContext.SignInAsync(QuizAuthDefaults.CookieScheme, principal, authProperties);

        var targetUrl = ResolveSafeRedirectUrl(Input.ReturnUrl, result.Account.Role);
        return LocalRedirect(targetUrl);
    }

    private void PopulateDemoHints()
    {
        if (_environment.IsDevelopment())
        {
            ShowDevelopmentDemoAccounts = true;
            DemoAccounts = _authGateway.GetDevelopmentDemoAccounts();
            DevelopmentDemoPassword = InMemoryAuthUiGateway.DefaultDemoPassword;
        }
    }

    private string ResolveSafeRedirectUrl(string? returnUrl, string role)
    {
        var defaultHome = string.Equals(role, QuizRoles.Teacher, StringComparison.Ordinal)
            ? QuizAuthDefaults.TeacherHomePath
            : QuizAuthDefaults.StudentHomePath;

        if (string.IsNullOrWhiteSpace(returnUrl) || !Url.IsLocalUrl(returnUrl))
        {
            return defaultHome;
        }

        if (returnUrl.StartsWith("/Account/", StringComparison.OrdinalIgnoreCase))
        {
            return defaultHome;
        }

        if (string.Equals(role, QuizRoles.Teacher, StringComparison.Ordinal)
            && returnUrl.StartsWith("/Student", StringComparison.OrdinalIgnoreCase))
        {
            return defaultHome;
        }

        if (string.Equals(role, QuizRoles.Student, StringComparison.Ordinal)
            && returnUrl.StartsWith("/Teacher", StringComparison.OrdinalIgnoreCase))
        {
            return defaultHome;
        }

        return returnUrl;
    }

    public sealed class LoginInputModel
    {
        [Required(ErrorMessage = "Username is required.")]
        [StringLength(64)]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required.")]
        [DataType(DataType.Password)]
        [StringLength(128)]
        public string Password { get; set; } = string.Empty;

        public string? ReturnUrl { get; set; }
    }
}
