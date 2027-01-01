using OnlineQuiz.Application.Contracts.Grading;

namespace OnlineQuiz.Application.Abstractions;

public interface ISubmittedAttemptGradingSource
{
    Task<SubmittedAttemptGradingPayload?> GetSubmittedAttemptForGradingAsync(
        int attemptId,
        CancellationToken cancellationToken = default);
}
