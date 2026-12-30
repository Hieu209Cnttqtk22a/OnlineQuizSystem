using System.Net;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Web;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S1T06NavigationAndAccessDeniedTests
{
    [Fact]
    public async Task TeacherNavigation_ShowsOnlyTeacherLinks_AndHidesStudentAndAdminLinks()
    {
        using var factory = new QuizWebApplicationFactory(useTestHeaderAuth: true);
        using var client = factory.CreateRoleClient(1, "teacher1", "Teacher One", QuizRoles.Teacher);

        var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("My quizzes", html);
        Assert.Contains("/Teacher/Quizzes", html);
        Assert.Contains("Class results", html);
        Assert.Contains("/Teacher/Results", html);
        Assert.Contains("Teacher view", html);
        Assert.Contains("Teacher One", html);
        Assert.DoesNotContain("Quiz catalog", html);
        Assert.DoesNotContain("My history", html);
        Assert.DoesNotContain("/Student/Quizzes", html);
        Assert.DoesNotContain("Admin", html);
    }

    [Fact]
    public async Task StudentNavigation_ShowsOnlyStudentLinks_AndHidesTeacherAndAdminLinks()
    {
        using var factory = new QuizWebApplicationFactory(useTestHeaderAuth: true);
        using var client = factory.CreateRoleClient(2, "student1", "Student One", QuizRoles.Student);

        var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Quiz catalog", html);
        Assert.Contains("/Student/Quizzes", html);
        Assert.Contains("My history", html);
        Assert.Contains("/Student/History", html);
        Assert.Contains("Student view", html);
        Assert.Contains("Student One", html);
        Assert.DoesNotContain("My quizzes", html);
        Assert.DoesNotContain("Class results", html);
        Assert.DoesNotContain("/Teacher/Quizzes", html);
        Assert.DoesNotContain("Admin", html);
    }

    [Fact]
    public async Task AnonymousLayout_HidesRoleWorkspaces_AndShowsSignInLink()
    {
        using var factory = new QuizWebApplicationFactory(useTestHeaderAuth: true);
        using var client = factory.CreateNoRedirectClient();

        var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Skip to content", html);
        Assert.Contains("/Account/Login", html);
        Assert.DoesNotContain("My quizzes", html);
        Assert.DoesNotContain("Quiz catalog", html);
        Assert.DoesNotContain("Class results", html);
        Assert.DoesNotContain("My history", html);
    }

    [Fact]
    public async Task AccessDeniedPage_ReturnsHttp403_WithClearGenericFeedback_ForStudent()
    {
        using var factory = new QuizWebApplicationFactory(useTestHeaderAuth: true);
        using var client = factory.CreateRoleClient(2, "student1", "Student One", QuizRoles.Student);

        var response = await client.GetAsync("/Account/AccessDenied");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Access denied", html);
        Assert.Contains("not available to your account role", html);
        Assert.Contains("/Student/Quizzes", html);
        Assert.DoesNotContain("StackTrace", html);
        Assert.DoesNotContain("SQLite", html);
    }

    [Fact]
    public async Task AccessDeniedPage_ReturnsHttp403_WithTeacherReturnLink_ForTeacher()
    {
        using var factory = new QuizWebApplicationFactory(useTestHeaderAuth: true);
        using var client = factory.CreateRoleClient(1, "teacher1", "Teacher One", QuizRoles.Teacher);

        var response = await client.GetAsync("/Account/AccessDenied");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Access denied", html);
        Assert.Contains("/Teacher/Quizzes", html);
    }

    [Fact]
    public async Task AccessDeniedPage_ReturnsHttp403_WithSignInLink_ForAnonymous()
    {
        using var factory = new QuizWebApplicationFactory(useTestHeaderAuth: true);
        using var client = factory.CreateNoRedirectClient();

        var response = await client.GetAsync("/Account/AccessDenied");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Contains("Access denied", html);
        Assert.Contains("/Account/Login", html);
    }

    [Fact]
    public async Task UnknownRoute_ReturnsSanitizedHttp404_WithNotFoundPage()
    {
        using var factory = new QuizWebApplicationFactory(useTestHeaderAuth: true);
        using var client = factory.CreateRoleClient(2, "student1", "Student One", QuizRoles.Student);

        var response = await client.GetAsync("/does-not-exist-999");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Page not found", html);
        Assert.Contains("/Student/Quizzes", html);
    }

    [Fact]
    public async Task QuizroomStylesheet_IsServedSuccessfully()
    {
        using var factory = new QuizWebApplicationFactory(useTestHeaderAuth: true);
        using var client = factory.CreateNoRedirectClient();

        var response = await client.GetAsync("/css/site.css");
        var css = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("--color-pine: #174636", css);
    }

    [Fact]
    public async Task UnsupportedRoleClaim_DoesNotRenderTeacherOrStudentNavigation()
    {
        using var factory = new QuizWebApplicationFactory(useTestHeaderAuth: true);
        using var client = factory.CreateRoleClient(99, "admin", "Admin User", "Admin");

        var response = await client.GetAsync("/");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.DoesNotContain("My quizzes", html);
        Assert.DoesNotContain("Class results", html);
        Assert.DoesNotContain("Quiz catalog", html);
        Assert.DoesNotContain("My history", html);
    }
}
