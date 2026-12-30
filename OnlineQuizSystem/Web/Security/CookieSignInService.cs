using System.Globalization;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using OnlineQuiz.Application.Features.Authentication.SignIn;

namespace OnlineQuizSystem.Web.Security;

public sealed class CookieSignInService : ICookieSignInService
{
    public async Task SignInAsync(HttpContext httpContext, SignInResult result, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(httpContext);
        ArgumentNullException.ThrowIfNull(result);

        if (!result.Succeeded)
        {
            throw new InvalidOperationException("An unsuccessful sign-in result cannot establish an authenticated session.");
        }

        cancellationToken.ThrowIfCancellationRequested();

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, result.UserId.ToString(CultureInfo.InvariantCulture)),
            new(ClaimTypes.Name, result.Username),
            new(ClaimTypes.Role, result.Role),
            new("full_name", result.FullName)
        };

        var identity = new ClaimsIdentity(claims, QuizAuthDefaults.CookieScheme);
        var principal = new ClaimsPrincipal(identity);

        var properties = new AuthenticationProperties
        {
            IsPersistent = false,
            IssuedUtc = DateTimeOffset.UtcNow,
            ExpiresUtc = DateTimeOffset.UtcNow.Add(QuizAuthDefaults.CookieLifetime)
        };

        await httpContext.SignInAsync(QuizAuthDefaults.CookieScheme, principal, properties);
    }
}
