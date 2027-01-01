using OnlineQuiz.Application.Contracts.Student;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Abstractions;

public interface IAttemptPersistenceRepository
{
    Task<AttemptStartResult> StartAttemptAsync(
        int studentId,
        int quizId,
        DateTime? startedAtUtc = null,
        CancellationToken cancellationToken = default);

    Task<AttemptSubmitResult> SubmitAnswersAtomicallyAsync(
        int studentId,
        int attemptId,
        IReadOnlyCollection<SelectedAnswerInput> selectedAnswers,
        DateTime? submittedAtUtc = null,
        CancellationToken cancellationToken = default);

    Task<Attempt?> FindOwnedAttemptAsync(
        int studentId,
        int attemptId,
        CancellationToken cancellationToken = default);
}
