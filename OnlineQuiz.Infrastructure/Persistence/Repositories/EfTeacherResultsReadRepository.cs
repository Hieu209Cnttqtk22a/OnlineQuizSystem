using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Contracts.Teacher;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfTeacherResultsReadRepository : ITeacherResultsReadRepository
{
    private readonly QuizDbContext _dbContext;

    public EfTeacherResultsReadRepository(QuizDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<TeacherQuizResultsQueryResult> GetOwnedPublishedQuizResultsAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        if (teacherId <= 0)
        {
            return TeacherQuizResultsQueryResult.Forbidden();
        }

        var isTeacher = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.UserId == teacherId && user.Role == UserRole.Teacher, cancellationToken);

        if (!isTeacher)
        {
            return TeacherQuizResultsQueryResult.Forbidden();
        }

        if (quizId <= 0)
        {
            return TeacherQuizResultsQueryResult.NotFound();
        }

        var quizMetadata = await _dbContext.Quizzes
            .AsNoTracking()
            .Where(quiz => quiz.QuizId == quizId)
            .Select(quiz => new
            {
                quiz.QuizId,
                quiz.TeacherId,
                quiz.Status,
                quiz.Title
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (quizMetadata is null)
        {
            return TeacherQuizResultsQueryResult.NotFound();
        }

        if (quizMetadata.TeacherId != teacherId)
        {
            return TeacherQuizResultsQueryResult.Forbidden();
        }

        if (quizMetadata.Status != QuizStatus.Published)
        {
            return TeacherQuizResultsQueryResult.QuizNotPublished();
        }

        var rows = await _dbContext.AttemptSummaries
            .AsNoTracking()
            .Where(row => row.QuizId == quizId
                && row.TeacherId == teacherId
                && row.QuizStatus == QuizStatus.Published
                && row.Status == AttemptStatus.Graded
                && row.CorrectCount != null
                && row.TotalCount != null
                && row.ScorePct != null
                && row.GradedAtUtc != null)
            .OrderByDescending(row => row.GradedAtUtc)
            .ThenByDescending(row => row.AttemptId)
            .Select(row => new TeacherQuizAttemptResultRowDto(
                row.AttemptId,
                row.QuizId,
                row.QuizTitle,
                row.StudentId,
                row.StudentUsername,
                row.StudentFullName,
                row.CorrectCount!.Value,
                row.TotalCount!.Value,
                row.ScorePct!.Value,
                row.SubmittedAtUtc,
                row.GradedAtUtc!.Value))
            .ToListAsync(cancellationToken);

        return TeacherQuizResultsQueryResult.Found(quizMetadata.QuizId, quizMetadata.Title, rows);
    }
}
