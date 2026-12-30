using System.Net;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using OnlineQuiz.Application.Features.Authentication.SignIn;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence;
using OnlineQuiz.Integration.Tests.Web;
using OnlineQuizSystem.Web;
using OnlineQuizSystem.Web.Security;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class CookieSignInWebTests
{
    private static FormUrlEncodedContent Credentials(string username, string password)
        => new(new Dictionary<string, string>
        {
            ["username"] = username,
            ["password"] = password
        });

    [Fact]
    public void CookieAuthenticationOptions_AreConfiguredForSecureRoleSignIn()
    {
        using var factory = new QuizWebApplicationFactory();
        var options = factory.Services
            .GetRequiredService<IOptionsMonitor<CookieAuthenticationOptions>>()
            .Get(QuizAuthDefaults.CookieScheme);

        Assert.Equal("/Account/Login", options.LoginPath.Value);
        Assert.Equal("/Account/AccessDenied", options.AccessDeniedPath.Value);
        Assert.Equal(TimeSpan.FromHours(2), options.ExpireTimeSpan);
        Assert.True(options.SlidingExpiration);
        Assert.Equal("OnlineQuiz.Auth", options.Cookie.Name);
        Assert.True(options.Cookie.HttpOnly);
        Assert.Equal(SameSiteMode.Lax, options.Cookie.SameSite);
        Assert.Equal(CookieSecurePolicy.SameAsRequest, options.Cookie.SecurePolicy);
    }

    [Fact]
    public async Task Startup_MigratesDatabaseAndSeedsDefaultAccounts()
    {
        using var factory = new QuizWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuizDbContext>();

        var users = await dbContext.Users.AsNoTracking().OrderBy(user => user.UserId).ToListAsync();

        Assert.Equal(3, users.Count);
        Assert.Equal(new[] { "teacher1", "student1", "student2" }, users.Select(user => user.Username));
        Assert.Contains(users, user => user.Username == "teacher1" && user.Role == UserRole.Teacher);
        Assert.Contains(users, user => user.Username == "student1" && user.Role == UserRole.Student);
        Assert.Contains(users, user => user.Username == "student2" && user.Role == UserRole.Student);
    }

    [Fact]
    public async Task TeacherSignIn_IssuesHttpOnlyCookieAndAuthenticatesRoleClaims()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateCookieClient();

        var signInResponse = await client.PostAsync("/__test/signin", Credentials("teacher1", "Demo@123"));

        Assert.Equal(HttpStatusCode.NoContent, signInResponse.StatusCode);
        Assert.True(signInResponse.Headers.TryGetValues("Set-Cookie", out var cookies));
        var setCookie = string.Join("; ", cookies!);
        Assert.Contains("OnlineQuiz.Auth=", setCookie);
        Assert.Contains("httponly", setCookie, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("samesite=lax", setCookie, StringComparison.OrdinalIgnoreCase);

        var meResponse = await client.GetAsync("/__test/me");
        var body = await meResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        Assert.EndsWith("|teacher1|Teacher|Dr. Maya Chen", body);
    }

    [Fact]
    public async Task StudentSignIn_AuthenticatesStudentRoleClaims()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateCookieClient();

        var signInResponse = await client.PostAsync("/__test/signin", Credentials("student1", "Demo@123"));
        Assert.Equal(HttpStatusCode.NoContent, signInResponse.StatusCode);

        var meResponse = await client.GetAsync("/__test/me");
        var body = await meResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        Assert.EndsWith("|student1|Student|Alex Rivera", body);
    }

    [Fact]
    public async Task InvalidCredentials_ReturnUnauthorized_WithoutIssuingCookie()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateCookieClient();

        var failedSignIn = await client.PostAsync("/__test/signin", Credentials("teacher1", "Wrong@123"));

        Assert.Equal(HttpStatusCode.Unauthorized, failedSignIn.StatusCode);
        Assert.False(failedSignIn.Headers.Contains("Set-Cookie"));

        var meResponse = await client.GetAsync("/__test/me");
        Assert.Equal(HttpStatusCode.Unauthorized, meResponse.StatusCode);
    }

    [Fact]
    public async Task UnknownUsername_ReturnsUnauthorized_WithoutIssuingCookie()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateCookieClient();

        var failedSignIn = await client.PostAsync("/__test/signin", Credentials("missing-user", "Demo@123"));

        Assert.Equal(HttpStatusCode.Unauthorized, failedSignIn.StatusCode);
        Assert.False(failedSignIn.Headers.Contains("Set-Cookie"));
    }

    [Fact]
    public async Task TamperedAuthCookie_DoesNotAuthenticate()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateNoCookieClient();
        client.DefaultRequestHeaders.Add("Cookie", "OnlineQuiz.Auth=tampered-cookie-value");

        var response = await client.GetAsync("/__test/me");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public void SignInServices_AreRegisteredInCompositionRoot()
    {
        using var factory = new QuizWebApplicationFactory();
        using var scope = factory.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ISignInUseCase>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ICookieSignInService>());
    }
}
