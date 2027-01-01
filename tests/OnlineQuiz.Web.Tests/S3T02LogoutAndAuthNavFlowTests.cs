using System.Net;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S3T02LogoutAndAuthNavFlowTests
{
    [Fact]
    public async Task AuthenticatedNav_ContainsPostLogoutFormWithAntiforgery_AndPostSignOutRevokesSession()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var quizzesHtml = await teacherClient.GetStringAsync("/Teacher/Quizzes");
        Assert.Contains("action=\"/Account/Logout\"", quizzesHtml, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("aria-label=\"Sign out\"", quizzesHtml);

        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(quizzesHtml);
        using var logoutForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        });

        var logoutResp = await teacherClient.PostAsync("/Account/Logout", logoutForm);
        Assert.Equal(HttpStatusCode.Redirect, logoutResp.StatusCode);
        Assert.Equal("/Account/Login", logoutResp.Headers.Location?.ToString());

        // Subsequent request to protected route must challenge to Login (WEB-12)
        var afterLogoutResp = await teacherClient.GetAsync("/Teacher/Quizzes");
        Assert.Equal(HttpStatusCode.Redirect, afterLogoutResp.StatusCode);
        Assert.Equal("/Account/Login", afterLogoutResp.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task GetLogout_DoesNotSignOutAuthenticatedUser()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var getLogoutResp = await teacherClient.GetAsync("/Account/Logout");
        Assert.Equal(HttpStatusCode.Redirect, getLogoutResp.StatusCode);
        Assert.Equal("/Teacher/Quizzes", getLogoutResp.Headers.Location?.ToString());

        var protectedResp = await teacherClient.GetAsync("/Teacher/Quizzes");
        Assert.Equal(HttpStatusCode.OK, protectedResp.StatusCode);
    }

    [Fact]
    public async Task PostLogout_WithoutAntiforgeryToken_Returns400_AndPreservesSession()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        using var emptyForm = new FormUrlEncodedContent(new Dictionary<string, string>());
        var logoutResp = await teacherClient.PostAsync("/Account/Logout", emptyForm);

        Assert.Equal(HttpStatusCode.BadRequest, logoutResp.StatusCode);

        var protectedResp = await teacherClient.GetAsync("/Teacher/Quizzes");
        Assert.Equal(HttpStatusCode.OK, protectedResp.StatusCode);
    }

    [Fact]
    public async Task AnonymousLogout_HandledSafely_RedirectsToLogin()
    {
        using var factory = new QuizWebApplicationFactory();
        using var anonClient = factory.CreateNoRedirectClient();

        var getResp = await anonClient.GetAsync("/Account/Logout");
        Assert.Equal(HttpStatusCode.Redirect, getResp.StatusCode);
        Assert.Equal("/Account/Login", getResp.Headers.Location?.ToString());

        var loginHtml = await anonClient.GetStringAsync("/Account/Login");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(loginHtml);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        });
        var postResp = await anonClient.PostAsync("/Account/Logout", form);
        Assert.Equal(HttpStatusCode.Redirect, postResp.StatusCode);
        Assert.Equal("/Account/Login", postResp.Headers.Location?.ToString());
    }
}
