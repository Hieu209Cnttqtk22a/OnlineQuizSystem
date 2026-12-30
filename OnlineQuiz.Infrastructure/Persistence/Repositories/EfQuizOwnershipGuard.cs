using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfQuizOwnershipGuard : IQuizOwnershipGuard
{
    private readonly QuizDbContext _dbContext;

    public EfQuizOwnershipGuard(QuizDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> IsOwnedByTeacherAsync(
        int quizId,
        int teacherId,
        CancellationToken cancellationToken = default)
    {
        if (quizId <= 0 || teacherId <= 0)
        {
            return false;
        }

        return await _dbContext.Quizzes
            .AsNoTracking()
            .AnyAsync(
                quiz => quiz.QuizId == quizId && quiz.TeacherId == teacherId,
                cancellationToken);
    }
}
