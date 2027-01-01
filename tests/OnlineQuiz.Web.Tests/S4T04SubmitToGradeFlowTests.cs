using System.Net;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S4T04SubmitToGradeFlowTests
{
    [Theory]
    [InlineData(5, 100.00)]
    [InlineData(4, 80.00)]
    [InlineData(3, 60.00)]
    [InlineData(0, 0.00)]
    public async Task SubmitToGrade_ComputesExactDeterministicScores_AndRedirectsToOwnResult(
        int correctAnswersToPick,
        decimal expectedScorePct)
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student2", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        var catalogHtml = await studentClient.GetStringAsync("/Student/Quizzes");
        var startToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(catalogHtml);
        await studentClient.PostAsync("/Student/Take/1?handler=Start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = startToken
        }));

        var attempt = store.Attempts.Single(a => a.StudentId == 4 && a.QuizId == 1 && a.Status == AttemptStatusNames.InProgress);
        var quiz = store.Quizzes.Single(q => q.QuizId == 1);

        var takeHtml = await studentClient.GetStringAsync("/Student/Take/1");
        var submitToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(takeHtml);

        var payload = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = submitToken,
            ["AttemptId"] = attempt.AttemptId.ToString(),
            // Forged client score fields must be completely ignored
            ["ScorePct"] = "100",
            ["CorrectCount"] = "5",
            ["IsCorrect"] = "true"
        };

        for (var i = 0; i < quiz.Questions.Count; i++)
        {
            var question = quiz.Questions[i];
            var choice = i < correctAnswersToPick
                ? question.Choices.Single(c => c.IsCorrect)
                : question.Choices.First(c => !c.IsCorrect);
            payload[$"Answers[{question.QuestionId}]"] = choice.ChoiceId.ToString();
        }

        var submitResp = await studentClient.PostAsync("/Student/Take/1", new FormUrlEncodedContent(payload));

        Assert.Equal(HttpStatusCode.Redirect, submitResp.StatusCode);
        Assert.Equal($"/Student/Result/{attempt.AttemptId}", submitResp.Headers.Location?.ToString());
        Assert.Equal(AttemptStatusNames.Graded, attempt.Status);
        Assert.Equal(correctAnswersToPick, attempt.CorrectCount);
        Assert.Equal(5, attempt.TotalCount);
        Assert.Equal(expectedScorePct, attempt.ScorePct);
    }

    [Fact]
    public async Task GradingFailureAfterSubmit_PreservesSubmittedAttempt_ShowsSafeError_AndAllowsRetry()
    {
        var innerStore = new InMemoryQuizUiStore();
        var flakyService = new FailOnceGradeStudentQuizService(innerStore);

        using var factory = new QuizWebApplicationFactory(configureServices: services =>
        {
            services.RemoveAll<IStudentQuizUiService>();
            services.AddSingleton<IStudentQuizUiService>(flakyService);
        });

        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var catalogHtml = await studentClient.GetStringAsync("/Student/Quizzes");
        var startToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(catalogHtml);
        await studentClient.PostAsync("/Student/Take/1?handler=Start", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = startToken
        }));

        var attempt = innerStore.Attempts.Single(a => a.StudentId == 3 && a.QuizId == 1 && a.Status == AttemptStatusNames.InProgress);
        var quiz = innerStore.Quizzes.Single(q => q.QuizId == 1);

        var takeHtml = await studentClient.GetStringAsync("/Student/Take/1");
        var submitToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(takeHtml);
        var payload = new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = submitToken,
            ["AttemptId"] = attempt.AttemptId.ToString(),
            [$"Answers[{quiz.Questions[0].QuestionId}]"] = quiz.Questions[0].Choices.Single(c => c.IsCorrect).ChoiceId.ToString()
        };

        // First submit: answers persist as Submitted, grading throws transient error
        var submitResp = await studentClient.PostAsync("/Student/Take/1", new FormUrlEncodedContent(payload));
        Assert.Equal(HttpStatusCode.Redirect, submitResp.StatusCode);
        var pendingLocation = submitResp.Headers.Location?.ToString() ?? string.Empty;
        Assert.StartsWith("/Student/Take/1?submittedAttemptId=", pendingLocation, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(AttemptStatusNames.Submitted, attempt.Status);

        var pendingHtml = await studentClient.GetStringAsync(pendingLocation);
        Assert.Contains("temporary problem", pendingHtml);
        Assert.Contains("Retry grading", pendingHtml);
        Assert.DoesNotContain("SimulatedGradingException", pendingHtml);
        Assert.DoesNotContain("StackTrace", pendingHtml);

        // Retry grading via POST succeeds and redirects to /Student/Result/{attemptId}
        var retryToken = QuizWebApplicationFactory.ExtractAntiforgeryToken(pendingHtml);
        var retryResp = await studentClient.PostAsync(
            "/Student/Take/1?handler=RetryGrade",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["__RequestVerificationToken"] = retryToken,
                ["AttemptId"] = attempt.AttemptId.ToString()
            }));

        Assert.Equal(HttpStatusCode.Redirect, retryResp.StatusCode);
        Assert.Equal($"/Student/Result/{attempt.AttemptId}", retryResp.Headers.Location?.ToString());
        Assert.Equal(AttemptStatusNames.Graded, attempt.Status);
        Assert.Equal(1, attempt.CorrectCount);
        Assert.Equal(20.00m, attempt.ScorePct);
    }

    private sealed class FailOnceGradeStudentQuizService : IStudentQuizUiService
    {
        private readonly IStudentQuizUiService _inner;
        private bool _failedOnce;

        public FailOnceGradeStudentQuizService(IStudentQuizUiService inner) => _inner = inner;

        public Task<IReadOnlyList<StudentQuizCatalogItem>> GetPublishedCatalogAsync(int studentId, CancellationToken cancellationToken = default)
            => _inner.GetPublishedCatalogAsync(studentId, cancellationToken);

        public Task<StudentQuizDetail?> GetPublishedQuizDetailAsync(int studentId, int quizId, CancellationToken cancellationToken = default)
            => _inner.GetPublishedQuizDetailAsync(studentId, quizId, cancellationToken);

        public Task<StudentTakeSession?> GetTakeSessionAsync(int studentId, int quizId, CancellationToken cancellationToken = default)
            => _inner.GetTakeSessionAsync(studentId, quizId, cancellationToken);

        public Task<StartAttemptUiResult> StartOrResumeAttemptAsync(int studentId, string studentUsername, string studentFullName, int quizId, CancellationToken cancellationToken = default)
            => _inner.StartOrResumeAttemptAsync(studentId, studentUsername, studentFullName, quizId, cancellationToken);

        public Task<SubmitAttemptUiResult> SubmitAttemptAsync(int studentId, int quizId, int attemptId, IReadOnlyDictionary<int, int> selectedChoicesByQuestionId, CancellationToken cancellationToken = default)
            => _inner.SubmitAttemptAsync(studentId, quizId, attemptId, selectedChoicesByQuestionId, cancellationToken);

        public Task<StudentSubmissionConfirmation?> GetSubmittedConfirmationAsync(int studentId, int attemptId, CancellationToken cancellationToken = default)
            => _inner.GetSubmittedConfirmationAsync(studentId, attemptId, cancellationToken);

        public Task<GradeAttemptUiResult> GradeSubmittedAttemptAsync(int studentId, int attemptId, CancellationToken cancellationToken = default)
        {
            if (!_failedOnce)
            {
                _failedOnce = true;
                throw new InvalidOperationException("SimulatedGradingException: sensitive internal error");
            }

            return _inner.GradeSubmittedAttemptAsync(studentId, attemptId, cancellationToken);
        }

        public Task<StudentAttemptResultItem?> GetStudentAttemptResultAsync(int studentId, int attemptId, CancellationToken cancellationToken = default)
            => _inner.GetStudentAttemptResultAsync(studentId, attemptId, cancellationToken);

        public Task<IReadOnlyList<StudentAttemptResultItem>> GetStudentAttemptHistoryAsync(int studentId, CancellationToken cancellationToken = default)
            => _inner.GetStudentAttemptHistoryAsync(studentId, cancellationToken);
    }
}
