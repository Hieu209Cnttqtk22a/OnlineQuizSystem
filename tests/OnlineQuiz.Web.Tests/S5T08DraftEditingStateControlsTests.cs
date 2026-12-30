using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S5T08DraftEditingStateControlsTests
{
    [Fact]
    public async Task DraftEditor_ShowsEditQuestionButtons_WhilePublishedEditorAndPreviewHideAllEditControls()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        var draftQuestionId = store.Quizzes.Single(q => q.QuizId == 2).Questions.Single().QuestionId;

        var draftEditHtml = await teacherClient.GetStringAsync("/Teacher/Edit/2");
        Assert.Contains($"/Teacher/Edit/2/Question/{draftQuestionId}", draftEditHtml);
        Assert.Contains("aria-label=\"Edit question 1\"", draftEditHtml);
        Assert.Contains("/Teacher/Publish/2", draftEditHtml);
        Assert.Contains("Add multiple-choice question", draftEditHtml);

        var publishedEditHtml = await teacherClient.GetStringAsync("/Teacher/Edit/1");
        Assert.DoesNotContain("/Teacher/Edit/1/Question/", publishedEditHtml);
        Assert.DoesNotContain("aria-label=\"Edit question", publishedEditHtml);
        Assert.DoesNotContain("/Teacher/Publish/1", publishedEditHtml);
        Assert.DoesNotContain("Add multiple-choice question", publishedEditHtml);
        Assert.Contains("Quiz is locked", publishedEditHtml);
        Assert.Contains("/Teacher/Results/1", publishedEditHtml);

        var publishedViewHtml = await teacherClient.GetStringAsync("/Teacher/View/1");
        Assert.DoesNotContain("/Teacher/Edit/1/Question/", publishedViewHtml);
        Assert.Contains("/Teacher/Results/1", publishedViewHtml);
    }

    [Fact]
    public async Task FullLifecycle_CreateAddEditPublishLock_ThenStudentTakeGradeAndTeacherReview()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        // 1. Create Draft Quiz (US04)
        var createHtml = await teacherClient.GetStringAsync("/Teacher/Quizzes/Create");
        var createToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(createHtml);
        var createResp = await teacherClient.PostAsync("/Teacher/Quizzes/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = createToken,
            ["Input.Title"] = "Sprint 5 Final Assessment"
        }));
        Assert.Equal(HttpStatusCode.Redirect, createResp.StatusCode);
        var quiz = Assert.Single(store.Quizzes, q => q.Title == "Sprint 5 Final Assessment");
        var quizId = quiz.QuizId;

        // 2. Add Question in Draft (US05)
        var editHtml = await teacherClient.GetStringAsync($"/Teacher/Edit/{quizId}");
        var addToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(editHtml);
        var addResp = await teacherClient.PostAsync($"/Teacher/Edit/{quizId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = addToken,
            ["Input.Stem"] = "Initial stem",
            ["Input.OptionA"] = "Alpha",
            ["Input.OptionB"] = "Beta",
            ["Input.OptionC"] = "Gamma",
            ["Input.OptionD"] = "Delta",
            ["Input.CorrectLabel"] = "A"
        }));
        Assert.Equal(HttpStatusCode.Redirect, addResp.StatusCode);
        var question = Assert.Single(quiz.Questions);

        // 3. Edit Question via integrated Edit button in Draft (US06)
        var editAfterAddHtml = await teacherClient.GetStringAsync($"/Teacher/Edit/{quizId}");
        Assert.Contains($"/Teacher/Edit/{quizId}/Question/{question.QuestionId}", editAfterAddHtml);

        var editQHtml = await teacherClient.GetStringAsync($"/Teacher/Edit/{quizId}/Question/{question.QuestionId}");
        var editQToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(editQHtml);
        var editQResp = await teacherClient.PostAsync($"/Teacher/Edit/{quizId}/Question/{question.QuestionId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = editQToken,
            ["Input.Stem"] = "Final locked stem",
            ["Input.OptionA"] = "Alpha",
            ["Input.OptionB"] = "Beta",
            ["Input.OptionC"] = "Gamma (Correct)",
            ["Input.OptionD"] = "Delta",
            ["Input.CorrectLabel"] = "C"
        }));
        Assert.Equal(HttpStatusCode.Redirect, editQResp.StatusCode);
        Assert.Equal("Final locked stem", question.Stem);
        Assert.Equal("C", question.Choices.Single(c => c.IsCorrect).Label);

        // 4. Publish Quiz (US07)
        var publishGetHtml = await teacherClient.GetStringAsync($"/Teacher/Publish/{quizId}");
        var publishToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(publishGetHtml);
        var publishResp = await teacherClient.PostAsync($"/Teacher/Publish/{quizId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = publishToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, publishResp.StatusCode);
        Assert.Equal(QuizStatusNames.Published, quiz.Status);

        // 5. Verify Published lock on UI AND on direct POST (US06/US07)
        var postPublishEditHtml = await teacherClient.GetStringAsync($"/Teacher/Edit/{quizId}");
        Assert.DoesNotContain($"/Teacher/Edit/{quizId}/Question/{question.QuestionId}", postPublishEditHtml);
        Assert.Contains("Quiz is locked", postPublishEditHtml);

        var draftHtmlForToken = await teacherClient.GetStringAsync("/Teacher/Edit/2");
        var validToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(draftHtmlForToken);

        var forgedAddResp = await teacherClient.PostAsync($"/Teacher/Edit/{quizId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = validToken,
            ["Input.Stem"] = "Unauthorized post-publish question",
            ["Input.OptionA"] = "1",
            ["Input.OptionB"] = "2",
            ["Input.OptionC"] = "3",
            ["Input.OptionD"] = "4",
            ["Input.CorrectLabel"] = "A"
        }));
        Assert.Equal(HttpStatusCode.Conflict, forgedAddResp.StatusCode);
        Assert.Single(quiz.Questions);

        var forgedEditResp = await teacherClient.PostAsync($"/Teacher/Edit/{quizId}/Question/{question.QuestionId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = validToken,
            ["Input.Stem"] = "Tampered post-publish stem",
            ["Input.OptionA"] = "1",
            ["Input.OptionB"] = "2",
            ["Input.OptionC"] = "3",
            ["Input.OptionD"] = "4",
            ["Input.CorrectLabel"] = "A"
        }));
        Assert.Equal(HttpStatusCode.Conflict, forgedEditResp.StatusCode);
        Assert.Equal("Final locked stem", question.Stem);
        Assert.Equal("C", question.Choices.Single(c => c.IsCorrect).Label);

        // 6. Student browses, starts, submits, gets graded, views result and history (US08-US11)
        var catalogHtml = await studentClient.GetStringAsync("/Student/Quizzes");
        Assert.Contains("Sprint 5 Final Assessment", catalogHtml);
        var startToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(catalogHtml);
        var startResp = await studentClient.PostAsync($"/Student/Take/{quizId}?handler=Start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = startToken
        }));
        Assert.Equal(HttpStatusCode.Redirect, startResp.StatusCode);

        var attempt = store.Attempts.Single(a => a.QuizId == quizId && a.StudentId == 3);
        var takeHtml = await studentClient.GetStringAsync($"/Student/Take/{quizId}");
        Assert.DoesNotContain("is_correct", takeHtml, StringComparison.OrdinalIgnoreCase);

        var submitToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(takeHtml);
        var correctChoiceId = question.Choices.Single(c => c.Label == "C").ChoiceId;
        var submitResp = await studentClient.PostAsync($"/Student/Take/{quizId}", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = submitToken,
            ["AttemptId"] = attempt.AttemptId.ToString(),
            [$"Answers[{question.QuestionId}]"] = correctChoiceId.ToString()
        }));
        Assert.Equal(HttpStatusCode.Redirect, submitResp.StatusCode);
        Assert.Equal($"/Student/Result/{attempt.AttemptId}", submitResp.Headers.Location?.ToString());

        var resultHtml = await studentClient.GetStringAsync($"/Student/Result/{attempt.AttemptId}");
        Assert.Contains("100.00%", resultHtml);
        Assert.Contains("1 of 1 answers correct", resultHtml);

        var historyHtml = await studentClient.GetStringAsync("/Student/History");
        Assert.Contains("Sprint 5 Final Assessment", historyHtml);

        // 7. Teacher reviews class results (US12)
        var classResultsHtml = await teacherClient.GetStringAsync($"/Teacher/Results/{quizId}");
        Assert.Contains("Sprint 5 Final Assessment", classResultsHtml);
        Assert.Contains("@student1", classResultsHtml);
        Assert.Contains("100.00%", classResultsHtml);
    }
}
