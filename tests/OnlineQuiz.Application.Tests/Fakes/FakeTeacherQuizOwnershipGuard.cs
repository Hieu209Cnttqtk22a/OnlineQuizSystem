using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Tests.Fakes;

internal sealed class FakeTeacherQuizOwnershipGuard : ITeacherQuizOwnershipGuard
{
    public Dictionary<int, Quiz> QuizzesById { get; } = new();

    public int EnsureCount { get; private set; }

    public int FindCount { get; private set; }

    public Task<OwnershipAccessResult> EnsureOwnsQuizAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        EnsureCount++;

        if (teacherId <= 0)
        {
            return Task.FromResult(OwnershipAccessResult.Forbidden());
        }

        if (!QuizzesById.TryGetValue(quizId, out var quiz))
        {
            return Task.FromResult(OwnershipAccessResult.NotFound());
        }

        return Task.FromResult(quiz.TeacherId == teacherId
            ? OwnershipAccessResult.Allowed(quizId)
            : OwnershipAccessResult.Forbidden());
    }

    public Task<Quiz?> FindOwnedQuizAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        FindCount++;

        if (teacherId <= 0 || quizId <= 0)
        {
            return Task.FromResult<Quiz?>(null);
        }

        return Task.FromResult(
            QuizzesById.TryGetValue(quizId, out var quiz) && quiz.TeacherId == teacherId
                ? quiz
                : null);
    }
}
