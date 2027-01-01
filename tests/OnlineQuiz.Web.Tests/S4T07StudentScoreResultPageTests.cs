using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S4T07StudentScoreResultPageTests
{
    [Theory]
    [InlineData("student1", 1, "80.00%", "4 of 5 answers correct")]
    [InlineData("student1", 2, "100.00%", "5 of 5 answers correct")]
    [InlineData("student2", 3, "60.00%", "3 of 5 answers correct")]
    public async Task StudentViewsOwnGradedResult_DisplaysExactCountsAndPercentage(
        string username,
        int attemptId,
        string expectedPct,
        string expectedCounts)
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync(username, InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await studentClient.GetAsync($"/Student/Result/{attemptId}");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Week 1 Math Quiz", html);
        Assert.Contains("Graded", html);
        Assert.Contains(expectedPct, html);
        Assert.Contains(expectedCounts, html);
        Assert.DoesNotContain("is_correct", html, StringComparison.OrdinalIgnoreCase);

        var mainStart = html.IndexOf("<main", StringComparison.OrdinalIgnoreCase);
        var mainHtml = mainStart >= 0 ? html[mainStart..] : html;
        Assert.DoesNotContain("<form", mainHtml, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task StudentAccessingAnotherStudentsAttemptResult_ReturnsSanitized404()
    {
        using var factory = new QuizWebApplicationFactory();
        using var student1Client = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);

        // Attempt 3 belongs to student2 (60.00%)
        var response = await student1Client.GetAsync("/Student/Result/3");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Page not found", html);
        Assert.DoesNotContain("60.00%", html);
        Assert.DoesNotContain("student2", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task StudentAccessingUngradedInProgressAttemptResult_ReturnsSanitized404()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        var catalogHtml = await studentClient.GetStringAsync("/Student/Quizzes");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(catalogHtml);
        await studentClient.PostAsync("/Student/Take/1?handler=Start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

        var inProgress = store.Attempts.Single(a => a.StudentId == 3 && a.QuizId == 1 && a.Status == AttemptStatusNames.InProgress);
        var response = await studentClient.GetAsync($"/Student/Result/{inProgress.AttemptId}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task TeacherAccessingStudentResultPage_IsDeniedWithAccessDenied403()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await teacherClient.GetAsync("/Student/Result/1");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/AccessDenied", response.Headers.Location?.AbsolutePath);
    }
}
