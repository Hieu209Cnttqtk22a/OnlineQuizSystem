using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S3T07StudentQuizTakingSubmissionTests
{
    [Fact]
    public async Task StudentStartsAndSubmitsPublishedQuiz_SavesAnswersAtomically_WithoutExposingKeysOrFakeGrade()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        // 1. Start attempt via POST
        var catalogHtml = await studentClient.GetStringAsync("/Student/Quizzes");
        var startToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(catalogHtml);
        using var startForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = startToken
        });
        var startResp = await studentClient.PostAsync("/Student/Take/1?handler=Start", startForm);
        Assert.Equal(HttpStatusCode.Redirect, startResp.StatusCode);
        Assert.Equal("/Student/Take/1", startResp.Headers.Location?.ToString());

        // 2. Starting again resumes the same In Progress attempt (OPEN-04)
        var inProgressBefore = store.Attempts.Count(a => a.StudentId == 3 && a.QuizId == 1 && a.Status == AttemptStatusNames.InProgress);
        Assert.Equal(1, inProgressBefore);

        var startResp2 = await studentClient.PostAsync("/Student/Take/1?handler=Start", startForm);
        Assert.Equal(HttpStatusCode.Redirect, startResp2.StatusCode);
        Assert.Equal(1, store.Attempts.Count(a => a.StudentId == 3 && a.QuizId == 1 && a.Status == AttemptStatusNames.InProgress));

        var activeAttempt = store.Attempts.Single(a => a.StudentId == 3 && a.QuizId == 1 && a.Status == AttemptStatusNames.InProgress);

        // 3. GET Take page renders questions/choices with zero answer key leaks (WEB-08)
        var takeHtml = await studentClient.GetStringAsync("/Student/Take/1");
        Assert.Contains("Week 1 Math Quiz", takeHtml);
        Assert.Contains("Unanswered questions count as incorrect.", takeHtml);
        Assert.DoesNotContain("is_correct", takeHtml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("isCorrect", takeHtml, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Correct answer", takeHtml, StringComparison.OrdinalIgnoreCase);

        // 4. Submit partial/valid answers (OPEN-02 allows unanswered questions)
        var quiz = store.Quizzes.Single(q => q.QuizId == 1);
        var submitToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(takeHtml);
        var payload = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = submitToken,
            ["AttemptId"] = activeAttempt.AttemptId.ToString(),
            [$"Answers[{quiz.Questions[0].QuestionId}]"] = quiz.Questions[0].Choices[1].ChoiceId.ToString(),
            [$"Answers[{quiz.Questions[1].QuestionId}]"] = quiz.Questions[1].Choices[3].ChoiceId.ToString(),
            [$"Answers[{quiz.Questions[2].QuestionId}]"] = quiz.Questions[2].Choices[0].ChoiceId.ToString(),
            [$"Answers[{quiz.Questions[3].QuestionId}]"] = quiz.Questions[3].Choices[2].ChoiceId.ToString()
            // Question 5 intentionally unanswered per OPEN-02
        };

        using var submitForm = new FormUrlEncodedContent(payload);
        var submitResp = await studentClient.PostAsync("/Student/Take/1", submitForm);

        Assert.Equal(HttpStatusCode.Redirect, submitResp.StatusCode);
        var redirectLocation = submitResp.Headers.Location?.ToString() ?? string.Empty;
        Assert.StartsWith("/Student/Take/1?submittedAttemptId=", redirectLocation, StringComparison.OrdinalIgnoreCase);

        // Verify Sprint 3 -> Sprint 4 seam contract: Submitted only, NOT Graded yet
        Assert.Equal(AttemptStatusNames.Submitted, activeAttempt.Status);
        Assert.NotNull(activeAttempt.SubmittedAtUtc);
        Assert.Null(activeAttempt.GradedAtUtc);
        Assert.Null(activeAttempt.ScorePct);
        Assert.Equal(4, activeAttempt.SelectedChoicesByQuestionId.Count);

        var confirmHtml = await studentClient.GetStringAsync(redirectLocation);
        Assert.Contains("Answers submitted", confirmHtml);
        Assert.Contains("4 of 5 questions answered", confirmHtml);
        Assert.Contains("Submitted", confirmHtml);
    }

    [Fact]
    public async Task DoubleSubmitAlreadySubmittedAttempt_Returns409Conflict_WithNoDuplicateWrites()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        var catalogHtml = await studentClient.GetStringAsync("/Student/Quizzes");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(catalogHtml);
        using var startForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        });
        await studentClient.PostAsync("/Student/Take/1?handler=Start", startForm);
        var attempt = store.Attempts.Single(a => a.StudentId == 3 && a.QuizId == 1 && a.Status == AttemptStatusNames.InProgress);

        var takeHtml = await studentClient.GetStringAsync("/Student/Take/1");
        var submitToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(takeHtml);
        using var submitForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = submitToken,
            ["AttemptId"] = attempt.AttemptId.ToString()
        });

        var firstSubmit = await studentClient.PostAsync("/Student/Take/1", submitForm);
        Assert.Equal(HttpStatusCode.Redirect, firstSubmit.StatusCode);

        var submittedAtBefore = attempt.SubmittedAtUtc;

        using var duplicateForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = submitToken,
            ["AttemptId"] = attempt.AttemptId.ToString()
        });
        var secondSubmit = await studentClient.PostAsync("/Student/Take/1", duplicateForm);

        Assert.Equal(HttpStatusCode.Conflict, secondSubmit.StatusCode);
        Assert.Equal(submittedAtBefore, attempt.SubmittedAtUtc);
    }

    [Fact]
    public async Task ForgedChoiceFromWrongQuestion_IsRejectedAtomically_AndAttemptStaysInProgress()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        var catalogHtml = await studentClient.GetStringAsync("/Student/Quizzes");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(catalogHtml);
        using var startForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        });
        await studentClient.PostAsync("/Student/Take/1?handler=Start", startForm);
        var attempt = store.Attempts.Single(a => a.StudentId == 3 && a.QuizId == 1 && a.Status == AttemptStatusNames.InProgress);

        var quiz = store.Quizzes.Single(q => q.QuizId == 1);
        var takeHtml = await studentClient.GetStringAsync("/Student/Take/1");
        var submitToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(takeHtml);

        // Submit Question 0 paired with a ChoiceId belonging to Question 1 (cross-question forgery)
        using var forgedForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = submitToken,
            ["AttemptId"] = attempt.AttemptId.ToString(),
            [$"Answers[{quiz.Questions[0].QuestionId}]"] = quiz.Questions[1].Choices[0].ChoiceId.ToString()
        });

        var response = await studentClient.PostAsync("/Student/Take/1", forgedForm);
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("invalid for the submitted question", html, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(AttemptStatusNames.InProgress, attempt.Status);
        Assert.Empty(attempt.SelectedChoicesByQuestionId);
    }

    [Fact]
    public async Task StudentCannotStartOrTakeDraftQuiz_ReturnsSanitized404()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var attemptsBefore = store.Attempts.Count;

        var getResp = await studentClient.GetAsync("/Student/Take/3");
        Assert.Equal(HttpStatusCode.NotFound, getResp.StatusCode);

        var catalogHtml = await studentClient.GetStringAsync("/Student/Quizzes");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(catalogHtml);
        using var startForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token
        });
        var postResp = await studentClient.PostAsync("/Student/Take/3?handler=Start", startForm);

        Assert.Equal(HttpStatusCode.NotFound, postResp.StatusCode);
        Assert.Equal(attemptsBefore, store.Attempts.Count);
    }

    [Fact]
    public async Task StudentTwoCannotSubmitStudentOnesAttempt_ReturnsSanitized404()
    {
        using var factory = new QuizWebApplicationFactory();
        using var student1Client = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);
        using var student2Client = await factory.CreateSignedInClientAsync("student2", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        var s1Catalog = await student1Client.GetStringAsync("/Student/Quizzes");
        var s1Token = QuizWebApplicationFactory.ExtractAntiforgeryToken(s1Catalog);
        await student1Client.PostAsync("/Student/Take/1?handler=Start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = s1Token
        }));
        var s1Attempt = store.Attempts.Single(a => a.StudentId == 3 && a.QuizId == 1 && a.Status == AttemptStatusNames.InProgress);

        var s2Catalog = await student2Client.GetStringAsync("/Student/Quizzes");
        var s2Token = QuizWebApplicationFactory.ExtractAntiforgeryToken(s2Catalog);
        using var forgedSubmit = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = s2Token,
            ["AttemptId"] = s1Attempt.AttemptId.ToString()
        });

        var resp = await student2Client.PostAsync("/Student/Take/1", forgedSubmit);

        Assert.Equal(HttpStatusCode.NotFound, resp.StatusCode);
        Assert.Equal(AttemptStatusNames.InProgress, s1Attempt.Status);
    }

    [Fact]
    public async Task TeacherDirectPostToStudentTake_ReturnsHttp403()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>());
        var response = await teacherClient.PostAsync("/Student/Take/1?handler=Start", form);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
