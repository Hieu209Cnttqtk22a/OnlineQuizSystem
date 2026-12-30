using System.Net;
using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Integration.Tests.Web;
using OnlineQuizSystem.Web;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class RoleAuthorizationWebTests
{
    private static async Task<HttpClient> CreateSignedInClientAsync(QuizWebApplicationFactory factory, string username)
    {
        var client = factory.CreateCookieClient();
        var response = await client.PostAsync("/__test/signin", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["username"] = username,
            ["password"] = QuizWebApplicationFactory.DemoPassword
        }));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return client;
    }

    private static string Location(HttpResponseMessage response)
    {
        var location = response.Headers.Location;
        if (location is null)
        {
            return string.Empty;
        }

        return location.IsAbsoluteUri ? location.PathAndQuery : location.OriginalString;
    }

    [Fact]
    public async Task AnonymousUser_IsChallengedToLogin_OnTeacherRoute()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateNoCookieClient();

        var response = await client.GetAsync("/Teacher/Index");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/Login", Location(response));
    }

    [Fact]
    public async Task AnonymousUser_IsChallengedToLogin_OnStudentRoute()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateNoCookieClient();

        var response = await client.GetAsync("/Student/Index");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/Login", Location(response));
    }

    [Fact]
    public async Task Teacher_CanAccessTeacherRoute_AndIsRedirectedToWorkspaceHome()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = await CreateSignedInClientAsync(factory, "teacher1");

        var response = await client.GetAsync("/Teacher/Index");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(QuizAuthDefaults.TeacherHomePath, Location(response));
    }

    [Fact]
    public async Task Teacher_IsDeniedAccessToStudentRoute()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = await CreateSignedInClientAsync(factory, "teacher1");

        var response = await client.GetAsync("/Student/Index");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/AccessDenied", Location(response));
    }

    [Fact]
    public async Task Student_CanAccessStudentRoute_AndIsRedirectedToWorkspaceHome()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = await CreateSignedInClientAsync(factory, "student1");

        var response = await client.GetAsync("/Student/Index");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal(QuizAuthDefaults.StudentHomePath, Location(response));
    }

    [Fact]
    public async Task Student_IsDeniedAccessToTeacherRoute()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = await CreateSignedInClientAsync(factory, "student1");

        var response = await client.GetAsync("/Teacher/Index");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/AccessDenied", Location(response));
    }

    [Fact]
    public async Task Student_DirectPostToTeacherRoute_Returns403Forbidden()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = await CreateSignedInClientAsync(factory, "student1");

        var response = await client.PostAsync("/Teacher/Index", new StringContent(string.Empty));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task Teacher_DirectPostToStudentRoute_Returns403Forbidden()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = await CreateSignedInClientAsync(factory, "teacher1");

        var response = await client.PostAsync("/Student/Index", new StringContent(string.Empty));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task TamperedAuthCookie_IsChallengedToLogin_OnTeacherRoute()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateCookieClient();
        client.DefaultRequestHeaders.Add("Cookie", "OnlineQuiz.Auth=tampered-cookie-value");

        var response = await client.GetAsync("/Teacher/Index");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/Login", Location(response));
    }

    [Fact]
    public async Task AuthorizationPolicies_AllowOnlyMatchingRole()
    {
        using var factory = new QuizWebApplicationFactory();
        using var scope = factory.Services.CreateScope();
        var authorizationService = scope.ServiceProvider.GetRequiredService<IAuthorizationService>();

        var teacher = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "1"),
            new Claim(ClaimTypes.Name, "teacher1"),
            new Claim(ClaimTypes.Role, QuizRoles.Teacher)
        }, "test"));

        var student = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, "2"),
            new Claim(ClaimTypes.Name, "student1"),
            new Claim(ClaimTypes.Role, QuizRoles.Student)
        }, "test"));

        var anonymous = new ClaimsPrincipal(new ClaimsIdentity());

        Assert.True((await authorizationService.AuthorizeAsync(teacher, null, QuizRoles.TeacherOnlyPolicy)).Succeeded);
        Assert.False((await authorizationService.AuthorizeAsync(teacher, null, QuizRoles.StudentOnlyPolicy)).Succeeded);
        Assert.False((await authorizationService.AuthorizeAsync(student, null, QuizRoles.TeacherOnlyPolicy)).Succeeded);
        Assert.True((await authorizationService.AuthorizeAsync(student, null, QuizRoles.StudentOnlyPolicy)).Succeeded);
        Assert.False((await authorizationService.AuthorizeAsync(anonymous, null, QuizRoles.TeacherOnlyPolicy)).Succeeded);
        Assert.False((await authorizationService.AuthorizeAsync(anonymous, null, QuizRoles.StudentOnlyPolicy)).Succeeded);
    }
}
