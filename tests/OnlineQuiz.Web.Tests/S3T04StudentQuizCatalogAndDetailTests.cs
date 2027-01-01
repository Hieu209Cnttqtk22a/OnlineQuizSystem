using System.Net;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S3T04StudentQuizCatalogAndDetailTests
{
    [Fact]
    public async Task StudentCatalog_ShowsPublishedQuizzesOnly_AndHidesAllDrafts()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await studentClient.GetAsync("/Student/Quizzes");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Week 1 Math Quiz", html);
        Assert.Contains("World History Essentials", html);
        Assert.DoesNotContain("Cell Biology Fundamentals", html);
        Assert.DoesNotContain("Teacher Two Private Draft", html);
        Assert.DoesNotContain("is_correct", html, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task StudentDetail_PublishedQuiz_RendersOverviewWithoutAnswerKeys()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await studentClient.GetAsync("/Student/Quizzes/Detail/1");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Week 1 Math Quiz", html);
        Assert.Contains("Assessment overview", html);
        Assert.DoesNotContain("is_correct", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("isCorrect", html, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Correct answer", html, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(2)]
    [InlineData(3)]
    [InlineData(4)]
    [InlineData(999)]
    public async Task StudentDirectDraftOrUnknownDetailUrl_ReturnsSanitized404_WithoutLeakingTitle(int quizId)
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await studentClient.GetAsync($"/Student/Quizzes/Detail/{quizId}");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Contains("Page not found", html);
        Assert.DoesNotContain("Cell Biology Fundamentals", html);
        Assert.DoesNotContain("Teacher Two Private Draft", html);
    }

    [Fact]
    public async Task TeacherAccessingStudentCatalog_IsDeniedWithAccessDenied403()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await teacherClient.GetAsync("/Student/Quizzes");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/AccessDenied", response.Headers.Location?.AbsolutePath);

        var deniedResp = await teacherClient.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.Forbidden, deniedResp.StatusCode);
    }

    [Fact]
    public void StudentReadModelTypes_NeverExposeCorrectAnswerKeyProperties()
    {
        var studentDtoTypes = new[]
        {
            typeof(StudentQuizCatalogItem),
            typeof(StudentQuizDetail),
            typeof(StudentQuestionItem),
            typeof(StudentChoiceItem)
        };

        foreach (var dtoType in studentDtoTypes)
        {
            var props = dtoType.GetProperties();
            Assert.DoesNotContain(props, p =>
                p.Name.Contains("Correct", StringComparison.OrdinalIgnoreCase)
                || p.Name.Contains("Key", StringComparison.OrdinalIgnoreCase));
        }
    }
}
