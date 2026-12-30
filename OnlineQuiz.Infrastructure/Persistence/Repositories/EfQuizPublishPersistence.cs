using System.Data;
using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfQuizPublishPersistence : IQuizPublishPersistence
{
    private readonly QuizDbContext _dbContext;

    public EfQuizPublishPersistence(QuizDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<QuizPublishPersistenceResult> PublishOwnedDraftAsync(
        int teacherId,
        int quizId,
        DateTime? publishedAtUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (teacherId <= 0)
        {
            return QuizPublishPersistenceResult.Forbidden();
        }

        var isTeacher = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.UserId == teacherId && user.Role == UserRole.Teacher, cancellationToken);

        if (!isTeacher)
        {
            return QuizPublishPersistenceResult.Forbidden();
        }

        if (quizId <= 0)
        {
            return QuizPublishPersistenceResult.NotFound();
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var quizMetadata = await _dbContext.Quizzes
                .AsNoTracking()
                .Where(quiz => quiz.QuizId == quizId)
                .Select(quiz => new { quiz.TeacherId, quiz.Status })
                .SingleOrDefaultAsync(cancellationToken);

            if (quizMetadata is null)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return QuizPublishPersistenceResult.NotFound();
            }

            if (quizMetadata.TeacherId != teacherId)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return QuizPublishPersistenceResult.Forbidden();
            }

            if (quizMetadata.Status == QuizStatus.Published)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return QuizPublishPersistenceResult.AlreadyPublished();
            }

            var ownedQuiz = await _dbContext.Quizzes
                .AsNoTracking()
                .Include(quiz => quiz.Questions)
                .ThenInclude(question => question.Choices)
                .SingleOrDefaultAsync(
                    quiz => quiz.QuizId == quizId && quiz.TeacherId == teacherId,
                    cancellationToken);

            if (ownedQuiz is null)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return QuizPublishPersistenceResult.NotFound();
            }

            try
            {
                ownedQuiz.Publish(publishedAtUtc);
            }
            catch (InvalidOperationException ex) when (ex.Message.StartsWith("PUBLISH_INVALID", StringComparison.Ordinal))
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return QuizPublishPersistenceResult.InvalidQuiz(ex.Message);
            }

            var effectivePublishedAt = ownedQuiz.PublishedAtUtc!.Value;

            var updatedRows = await _dbContext.Quizzes
                .Where(quiz => quiz.QuizId == quizId
                    && quiz.TeacherId == teacherId
                    && quiz.Status == QuizStatus.Draft)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(quiz => quiz.Status, QuizStatus.Published)
                        .SetProperty(quiz => quiz.PublishedAtUtc, effectivePublishedAt),
                    cancellationToken);

            if (updatedRows == 0)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return QuizPublishPersistenceResult.AlreadyPublished();
            }

            await transaction.CommitAsync(cancellationToken);
            return QuizPublishPersistenceResult.Published(quizId, effectivePublishedAt);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            _dbContext.ChangeTracker.Clear();
            throw;
        }
    }
}
