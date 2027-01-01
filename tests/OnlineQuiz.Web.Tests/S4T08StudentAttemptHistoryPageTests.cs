using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.InMemory;
using OnlineQuizSystem.Web;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S4T08StudentAttemptHistoryPageTests
{
    [Fact]
    public async Task StudentOneHistory_ShowsOwnMultipleGradedAttempts_NewestFirst_AndExcludesStudentTwo()
    {
        using var factory = new QuizWebApplicationFactory();
        using var student1Client = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await student1Client.GetAsync("/Student/History");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Week 1 Math Quiz", html);
        Assert.Contains("5 / 5", html);
        Assert.Contains("4 / 5", html);
        Assert.Contains("/Student/Result/2", html);
        Assert.Contains("/Student/Result/1", html);

        // Verify newest-first ordering (Q25 / US11-AC02): Attempt 2 (100.00%) before Attempt 1 (80.00%)
        var idx100 = html.IndexOf("100.00%", StringComparison.Ordinal);
        var idx80 = html.IndexOf("80.00%", StringComparison.Ordinal);
        Assert.True(idx100 > 0 && idx80 > idx100, "Newest graded attempt (100.00%) must appear before older attempt (80.00%).");

        // Must never leak student2's attempt (60.00%)
        Assert.DoesNotContain("60.00%", html);
        Assert.DoesNotContain("/Student/Result/3", html);
    }

    [Fact]
    public async Task StudentTwoHistory_IgnoresForgedStudentIdQueryParam_AndShowsOnlyOwnAttempts()
    {
        using var factory = new QuizWebApplicationFactory();
        using var student2Client = await factory.CreateSignedInClientAsync("student2", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await student2Client.GetAsync("/Student/History?studentId=3");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("60.00%", html);
        Assert.Contains("3 / 5", html);
        Assert.DoesNotContain("100.00%", html);
        Assert.DoesNotContain("80.00%", html);
    }

    [Fact]
    public async Task StudentHistory_ExcludesUngradedInProgressAttempts()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student2", InMemoryAuthUiGateway.DefaultDemoPassword);

        // Start an In Progress attempt on Quiz 5 ("World History Essentials")
        var catalogHtml = await studentClient.GetStringAsync("/Student/Quizzes");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(catalogHtml);
        await studentClient.PostAsync("/Student/Take/5?handler=Start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        }));

        var historyHtml = await studentClient.GetStringAsync("/Student/History");
        Assert.DoesNotContain("World History Essentials", historyHtml);
    }

    [Fact]
    public async Task StudentWithNoGradedAttempts_SeesEmptyState()
    {
        using var factory = new QuizWebApplicationFactory(useTestHeaderAuth: true);
        using var newStudentClient = factory.CreateRoleClient(999, "student_new", "New Student", QuizRoles.Student);

        var response = await newStudentClient.GetAsync("/Student/History");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("No graded attempts yet", html);
    }

    [Fact]
    public async Task TeacherAccessingStudentHistory_IsDeniedWithAccessDenied403()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await teacherClient.GetAsync("/Student/History");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/AccessDenied", response.Headers.Location?.AbsolutePath);
    }
}
