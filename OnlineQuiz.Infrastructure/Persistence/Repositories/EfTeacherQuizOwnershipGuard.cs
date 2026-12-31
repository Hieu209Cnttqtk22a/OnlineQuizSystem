using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfTeacherQuizOwnershipGuard : ITeacherQuizOwnershipGuard
{
    private readonly QuizDbContext _dbContext;

    public EfTeacherQuizOwnershipGuard(QuizDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<OwnershipAccessResult> EnsureOwnsQuizAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        if (teacherId <= 0)
        {
            return OwnershipAccessResult.Forbidden();
        }

        var isTeacher = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.UserId == teacherId && user.Role == UserRole.Teacher, cancellationToken);

        if (!isTeacher)
        {
            return OwnershipAccessResult.Forbidden();
        }

        if (quizId <= 0)
        {
            return OwnershipAccessResult.NotFound();
        }

        var ownerTeacherId = await _dbContext.Quizzes
            .AsNoTracking()
            .Where(quiz => quiz.QuizId == quizId)
            .Select(quiz => (int?)quiz.TeacherId)
            .SingleOrDefaultAsync(cancellationToken);

        if (ownerTeacherId is null)
        {
            return OwnershipAccessResult.NotFound();
        }

        return ownerTeacherId.Value == teacherId
            ? OwnershipAccessResult.Allowed(quizId)
            : OwnershipAccessResult.Forbidden();
    }

    public async Task<Quiz?> FindOwnedQuizAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        if (teacherId <= 0 || quizId <= 0)
        {
            return null;
        }

        var isTeacher = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.UserId == teacherId && user.Role == UserRole.Teacher, cancellationToken);

        if (!isTeacher)
        {
            return null;
        }

        return await _dbContext.Quizzes
            .AsNoTracking()
            .SingleOrDefaultAsync(
                quiz => quiz.QuizId == quizId && quiz.TeacherId == teacherId,
                cancellationToken);
    }
}
