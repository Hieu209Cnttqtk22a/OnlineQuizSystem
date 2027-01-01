using System.Net;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S5T07TeacherClassResultsPageTests
{
    [Fact]
    public async Task TeacherViewsOwnPublishedQuizResults_ShowsAllAttemptsAcrossMultipleStudents_ReadOnly()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacher1Client = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await teacher1Client.GetAsync("/Teacher/Results/1");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Week 1 Math Quiz", html);
        // Course fixture Q26 / US12-AC01..02: >=2 students, 3 attempts (student1 100% & 80%, student2 60%)
        Assert.Contains("@student1", html);
        Assert.Contains("@student2", html);
        Assert.Contains("100.00%", html);
        Assert.Contains("80.00%", html);
        Assert.Contains("60.00%", html);
        Assert.Contains("5 / 5", html);
        Assert.Contains("4 / 5", html);
        Assert.Contains("3 / 5", html);
        Assert.Contains("data-attempt-id=\"1\"", html);
        Assert.Contains("data-attempt-id=\"2\"", html);
        Assert.Contains("data-attempt-id=\"3\"", html);

        // Read-only: zero POST forms inside <main> (US12-AC04)
        var mainStart = html.IndexOf("<main", StringComparison.OrdinalIgnoreCase);
        var mainHtml = mainStart >= 0 ? html[mainStart..] : html;
        Assert.DoesNotContain("method=\"post\"", mainHtml, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task TeacherResultsOverview_ShowsOnlyOwnedPublishedQuizzes_AndSupportsQuizFilterRedirect()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacher1Client = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var overviewHtml = await teacher1Client.GetStringAsync("/Teacher/Results");
        Assert.Contains("Week 1 Math Quiz", overviewHtml);
        Assert.DoesNotContain("World History Essentials", overviewHtml);
        Assert.DoesNotContain("Teacher Two Private Draft", overviewHtml);

        var filterResp = await teacher1Client.GetAsync("/Teacher/Results?quizId=1");
        Assert.Equal(HttpStatusCode.Redirect, filterResp.StatusCode);
        Assert.Equal("/Teacher/Results/1", filterResp.Headers.Location?.ToString());
    }

    [Fact]
    public async Task NonOwnerTeacherAccessingAnotherTeachersQuizResults_ReturnsSanitized404()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacher2Client = await factory.CreateSignedInClientAsync("teacher2", InMemoryAuthUiGateway.DefaultDemoPassword);

        // Quiz 1 belongs to teacher1
        var response = await teacher2Client.GetAsync("/Teacher/Results/1");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Page not found", html);
        Assert.DoesNotContain("Week 1 Math Quiz", html);
        Assert.DoesNotContain("student1", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("80.00%", html);
    }

    [Fact]
    public async Task TeacherAccessingDraftQuizResults_ReturnsSanitized404()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacher1Client = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await teacher1Client.GetAsync("/Teacher/Results/3");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task TeacherViewingOwnedPublishedQuizWithNoAttempts_ShowsEmptyState()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacher2Client = await factory.CreateSignedInClientAsync("teacher2", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await teacher2Client.GetAsync("/Teacher/Results/5");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("World History Essentials", html);
        Assert.Contains("No graded attempts yet", html);
    }

    [Fact]
    public async Task StudentAccessingTeacherClassResults_IsDeniedWithAccessDenied403()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await studentClient.GetAsync("/Teacher/Results/1");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/AccessDenied", response.Headers.Location?.AbsolutePath);
    }
}
