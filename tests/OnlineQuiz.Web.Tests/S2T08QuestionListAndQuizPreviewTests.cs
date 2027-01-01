using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S2T08QuestionListAndQuizPreviewTests
{
    [Fact]
    public async Task TeacherPreviewPublishedQuiz_ShowsOrderedQuestionsAndChoices_WithoutMutatingData()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var beforeUpdated = store.Quizzes.Single(q => q.QuizId == 1).UpdatedAtUtc;
        var beforeCount = store.Quizzes.Single(q => q.QuizId == 1).Questions.Count;

        var response = await teacherClient.GetAsync("/Teacher/View/1");
        var html = await response.Content.ReadAsStringAsync();
        var decodedHtml = WebUtility.HtmlDecode(html);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Week 1 Math Quiz", decodedHtml);
        Assert.Contains("Questions (5)", decodedHtml);
        Assert.Contains("Published & locked", decodedHtml);

        var q1Pos = decodedHtml.IndexOf("1. Solve for x: 2x + 5 = 13.", StringComparison.Ordinal);
        var q2Pos = decodedHtml.IndexOf("2. What is the slope of y = 3x - 2?", StringComparison.Ordinal);
        var q5Pos = decodedHtml.IndexOf("5. What is the y-intercept of y = -2x + 7?", StringComparison.Ordinal);
        Assert.True(q1Pos > 0 && q2Pos > q1Pos && q5Pos > q2Pos, "Questions must render in ascending question_no order.");
        Assert.Contains("aria-label=\"Correct answer\"", html);
        var mainStart = html.IndexOf("<main", StringComparison.OrdinalIgnoreCase);
        var mainHtml = mainStart >= 0 ? html[mainStart..] : html;
        Assert.DoesNotContain("<form", mainHtml, StringComparison.OrdinalIgnoreCase);

        var afterQuiz = store.Quizzes.Single(q => q.QuizId == 1);
        Assert.Equal(beforeUpdated, afterQuiz.UpdatedAtUtc);
        Assert.Equal(beforeCount, afterQuiz.Questions.Count);
    }

    [Fact]
    public async Task TeacherEditEmptyDraft_ShowsEmptyQuestionListState_AndShowsIncompleteBadgeOnPartialDraft()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var emptyHtml = await teacherClient.GetStringAsync("/Teacher/Edit/3");
        Assert.Contains("Questions (0)", emptyHtml);
        Assert.Contains("No questions yet", emptyHtml);

        var partialHtml = await teacherClient.GetStringAsync("/Teacher/Edit/2");
        Assert.Contains("Questions (1)", partialHtml);
        Assert.Contains("Incomplete", partialHtml);
    }

    [Fact]
    public async Task ForeignTeacherAccessingPreview_ReturnsSanitized404()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacher1Client = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await teacher1Client.GetAsync("/Teacher/View/5");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("World History Essentials", html);
    }

    [Fact]
    public async Task StudentAccessingTeacherPreview_IsDeniedWithAccessDenied403()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await studentClient.GetAsync("/Teacher/View/1");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/AccessDenied", response.Headers.Location?.AbsolutePath);
    }
}
