using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Abstractions;

public interface ITeacherQuizOwnershipGuard
{
    Task<OwnershipAccessResult> EnsureOwnsQuizAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default);

    Task<Quiz?> FindOwnedQuizAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default);
}
