using OnlineQuiz.Application.Features.Authentication.SignIn;

namespace OnlineQuizSystem.Web.Security;

public interface ICookieSignInService
{
    Task SignInAsync(HttpContext httpContext, SignInResult result, CancellationToken cancellationToken = default);
}
