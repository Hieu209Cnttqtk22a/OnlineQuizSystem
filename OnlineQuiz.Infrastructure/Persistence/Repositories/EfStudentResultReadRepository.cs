using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Contracts.Student;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfStudentResultReadRepository : IStudentResultReadRepository
{
    private readonly QuizDbContext _dbContext;

    public EfStudentResultReadRepository(QuizDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<StudentAttemptResultDto?> GetOwnedGradedAttemptResultAsync(
        int studentId,
        int attemptId,
        CancellationToken cancellationToken = default)
    {
        if (studentId <= 0 || attemptId <= 0)
        {
            return null;
        }

        var isStudent = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.UserId == studentId && user.Role == UserRole.Student, cancellationToken);

        if (!isStudent)
        {
            return null;
        }

        return await _dbContext.AttemptSummaries
            .AsNoTracking()
            .Where(row => row.AttemptId == attemptId
                && row.StudentId == studentId
                && row.Status == AttemptStatus.Graded
                && row.CorrectCount != null
                && row.TotalCount != null
                && row.ScorePct != null
                && row.GradedAtUtc != null)
            .Select(row => new StudentAttemptResultDto(
                row.AttemptId,
                row.QuizId,
                row.QuizTitle,
                row.CorrectCount!.Value,
                row.TotalCount!.Value,
                row.ScorePct!.Value,
                row.SubmittedAtUtc,
                row.GradedAtUtc!.Value))
            .SingleOrDefaultAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<StudentAttemptHistoryItemDto>> ListOwnedGradedHistoryAsync(
        int studentId,
        CancellationToken cancellationToken = default)
    {
        if (studentId <= 0)
        {
            return Array.Empty<StudentAttemptHistoryItemDto>();
        }

        var isStudent = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.UserId == studentId && user.Role == UserRole.Student, cancellationToken);

        if (!isStudent)
        {
            return Array.Empty<StudentAttemptHistoryItemDto>();
        }

        return await _dbContext.AttemptSummaries
            .AsNoTracking()
            .Where(row => row.StudentId == studentId
                && row.Status == AttemptStatus.Graded
                && row.CorrectCount != null
                && row.TotalCount != null
                && row.ScorePct != null
                && row.GradedAtUtc != null)
            .OrderByDescending(row => row.GradedAtUtc)
            .ThenByDescending(row => row.AttemptId)
            .Select(row => new StudentAttemptHistoryItemDto(
                row.AttemptId,
                row.QuizId,
                row.QuizTitle,
                row.CorrectCount!.Value,
                row.TotalCount!.Value,
                row.ScorePct!.Value,
                row.GradedAtUtc!.Value))
            .ToListAsync(cancellationToken);
    }
}
