using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S2T07PublishConfirmationUiTests
{
    [Fact]
    public async Task PublishEmptyDraft_ShowsValidationIssue_AndBlocksDirectPost()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        var getResponse = await teacherClient.GetAsync("/Teacher/Publish/3");
        var getHtml = await getResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Contains("Add at least one complete question before publishing.", getHtml);
        Assert.Contains("disabled", getHtml, StringComparison.OrdinalIgnoreCase);

        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(getHtml);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        });

        var postResponse = await teacherClient.PostAsync("/Teacher/Publish/3", form);
        var postHtml = await postResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
        Assert.Contains("Add at least one complete question before publishing.", postHtml);
        Assert.Equal(QuizStatusNames.Draft, store.Quizzes.Single(q => q.QuizId == 3).Status);
    }

    [Fact]
    public async Task PublishIncompleteQuestionDraft_ShowsSpecificQuestionIssue_AndKeepsDraft()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        var getHtml = await teacherClient.GetStringAsync("/Teacher/Publish/2");
        Assert.Contains("Complete question 1", getHtml);

        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(getHtml);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        });

        var postResponse = await teacherClient.PostAsync("/Teacher/Publish/2", form);
        Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
        Assert.Equal(QuizStatusNames.Draft, store.Quizzes.Single(q => q.QuizId == 2).Status);
    }

    [Fact]
    public async Task PublishValidOneQuestionDraft_TransitionsToPublishedAndRedirectsToView()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        // Add 1 complete question to Draft quiz 3 (verifying >= 1 question publish gate)
        var editHtml = await teacherClient.GetStringAsync("/Teacher/Edit/3");
        var addToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(editHtml);
        using var addForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = addToken,
            ["Input.Stem"] = "What is the powerhouse of the cell?",
            ["Input.OptionA"] = "Nucleus",
            ["Input.OptionB"] = "Mitochondrion",
            ["Input.OptionC"] = "Ribosome",
            ["Input.OptionD"] = "Lysosome",
            ["Input.CorrectLabel"] = "B"
        });
        var addResp = await teacherClient.PostAsync("/Teacher/Edit/3", addForm);
        Assert.Equal(HttpStatusCode.Redirect, addResp.StatusCode);

        var publishGetHtml = await teacherClient.GetStringAsync("/Teacher/Publish/3");
        Assert.Contains("1 question is ready to publish.", publishGetHtml);

        var publishToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(publishGetHtml);
        using var publishForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = publishToken
        });

        var postResponse = await teacherClient.PostAsync("/Teacher/Publish/3", publishForm);
        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);
        Assert.Equal("/Teacher/View/3", postResponse.Headers.Location?.ToString());

        var quiz = store.Quizzes.Single(q => q.QuizId == 3);
        Assert.Equal(QuizStatusNames.Published, quiz.Status);
        Assert.NotNull(quiz.PublishedAtUtc);

        var viewHtml = await teacherClient.GetStringAsync("/Teacher/View/3");
        Assert.Contains("Published", viewHtml);
    }

    [Fact]
    public async Task RePublishingAlreadyPublishedQuiz_Returns409Conflict_AndPreservesTimestamp()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var originalPublishedAt = store.Quizzes.Single(q => q.QuizId == 1).PublishedAtUtc;

        var publishedGetHtml = await teacherClient.GetStringAsync("/Teacher/Publish/1");
        Assert.Contains("Already published", publishedGetHtml);

        var draftHtml = await teacherClient.GetStringAsync("/Teacher/Publish/3");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(draftHtml);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        });

        var postResponse = await teacherClient.PostAsync("/Teacher/Publish/1", form);

        Assert.Equal(HttpStatusCode.Conflict, postResponse.StatusCode);
        Assert.Equal(originalPublishedAt, store.Quizzes.Single(q => q.QuizId == 1).PublishedAtUtc);
    }

    [Fact]
    public async Task ForeignTeacherAccessingPublish_ReturnsSanitized404()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacher1Client = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var getResponse = await teacher1Client.GetAsync("/Teacher/Publish/4");
        Assert.Equal(HttpStatusCode.NotFound, getResponse.StatusCode);
    }

    [Fact]
    public async Task StudentDirectPostToPublish_ReturnsHttp403_AndLeavesDraftUntouched()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>());
        var response = await studentClient.PostAsync("/Teacher/Publish/3", form);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(QuizStatusNames.Draft, store.Quizzes.Single(q => q.QuizId == 3).Status);
    }
}
