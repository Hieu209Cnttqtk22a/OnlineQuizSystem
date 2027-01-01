using OnlineQuiz.Application.Contracts.Grading;

namespace OnlineQuiz.Application.Abstractions;

public interface IGradingPersistenceRepository
{
    Task<GradingPersistenceResult> GradeSubmittedAttemptAtomicallyAsync(
        int attemptId,
        DateTime? gradedAtUtc = null,
        CancellationToken cancellationToken = default);

    Task<GradingPersistenceResult> PersistGradedScoreAtomicallyAsync(
        int attemptId,
        int correctCount,
        int totalCount,
        decimal scorePct,
        DateTime? gradedAtUtc = null,
        CancellationToken cancellationToken = default);
}
