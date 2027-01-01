using System.Data;
using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Contracts.Grading;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfGradingPersistenceRepository : IGradingPersistenceRepository
{
    private readonly QuizDbContext _dbContext;

    public EfGradingPersistenceRepository(QuizDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<GradingPersistenceResult> GradeSubmittedAttemptAtomicallyAsync(
        int attemptId,
        DateTime? gradedAtUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (attemptId <= 0)
        {
            return GradingPersistenceResult.NotFound();
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var attemptState = await _dbContext.Attempts
                .AsNoTracking()
                .Where(attempt => attempt.AttemptId == attemptId)
                .Select(attempt => new
                {
                    attempt.AttemptId,
                    attempt.QuizId,
                    attempt.Status,
                    attempt.CorrectCount,
                    attempt.TotalCount,
                    attempt.ScorePct,
                    attempt.GradedAtUtc,
                    QuizStatus = attempt.Quiz!.Status
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (attemptState is null)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return GradingPersistenceResult.NotFound();
            }

            if (attemptState.Status == AttemptStatus.Graded)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return GradingPersistenceResult.AlreadyGraded(BuildSnapshot(
                    attemptState.AttemptId,
                    attemptState.CorrectCount,
                    attemptState.TotalCount,
                    attemptState.ScorePct,
                    attemptState.GradedAtUtc));
            }

            if (attemptState.Status != AttemptStatus.Submitted)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return GradingPersistenceResult.InvalidState("STATE_INVALID: Only a Submitted attempt can be graded.");
            }

            if (attemptState.QuizStatus != QuizStatus.Published)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return GradingPersistenceResult.InvalidState("STATE_INVALID: Quiz must be Published to grade an attempt.");
            }

            var totalCount = await _dbContext.Questions
                .AsNoTracking()
                .CountAsync(question => question.QuizId == attemptState.QuizId, cancellationToken);

            if (totalCount < 1)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return GradingPersistenceResult.InvalidState("STATE_INVALID: Quiz must have at least 1 question to grade.");
            }

            var correctCount = await _dbContext.Answers
                .AsNoTracking()
                .CountAsync(
                    answer => answer.AttemptId == attemptId
                        && answer.Choice != null
                        && answer.Choice.QuestionId == answer.QuestionId
                        && answer.Choice.IsCorrect,
                    cancellationToken);

            var scorePct = Math.Round(correctCount * 100m / totalCount, 2, MidpointRounding.AwayFromZero);
            var effectiveGradedAt = NormalizeUtc(gradedAtUtc ?? DateTime.UtcNow);

            var updatedRows = await _dbContext.Attempts
                .Where(attempt => attempt.AttemptId == attemptId && attempt.Status == AttemptStatus.Submitted)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(attempt => attempt.Status, AttemptStatus.Graded)
                        .SetProperty(attempt => attempt.CorrectCount, correctCount)
                        .SetProperty(attempt => attempt.TotalCount, totalCount)
                        .SetProperty(attempt => attempt.ScorePct, scorePct)
                        .SetProperty(attempt => attempt.GradedAtUtc, effectiveGradedAt),
                    cancellationToken);

            if (updatedRows == 0)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                var existing = await LoadGradedSnapshotAsync(attemptId, cancellationToken);
                return existing is not null
                    ? GradingPersistenceResult.AlreadyGraded(existing)
                    : GradingPersistenceResult.InvalidState("STATE_INVALID: Attempt is not in Submitted state.");
            }

            await transaction.CommitAsync(cancellationToken);
            return GradingPersistenceResult.Graded(
                new GradedAttemptSnapshot(attemptId, correctCount, totalCount, scorePct, effectiveGradedAt));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            _dbContext.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<GradingPersistenceResult> PersistGradedScoreAtomicallyAsync(
        int attemptId,
        int correctCount,
        int totalCount,
        decimal scorePct,
        DateTime? gradedAtUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (attemptId <= 0)
        {
            return GradingPersistenceResult.NotFound();
        }

        if (totalCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(totalCount), "Total question count must be at least 1.");
        }

        if (correctCount < 0 || correctCount > totalCount)
        {
            throw new ArgumentOutOfRangeException(nameof(correctCount), "Correct count must be between 0 and total count.");
        }

        if (scorePct < 0m || scorePct > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(scorePct), "Score percentage must be between 0 and 100.");
        }

        var normalizedScore = Math.Round(scorePct, 2, MidpointRounding.AwayFromZero);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var attemptState = await _dbContext.Attempts
                .AsNoTracking()
                .Where(attempt => attempt.AttemptId == attemptId)
                .Select(attempt => new
                {
                    attempt.AttemptId,
                    attempt.Status,
                    attempt.CorrectCount,
                    attempt.TotalCount,
                    attempt.ScorePct,
                    attempt.GradedAtUtc
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (attemptState is null)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return GradingPersistenceResult.NotFound();
            }

            if (attemptState.Status == AttemptStatus.Graded)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return GradingPersistenceResult.AlreadyGraded(BuildSnapshot(
                    attemptState.AttemptId,
                    attemptState.CorrectCount,
                    attemptState.TotalCount,
                    attemptState.ScorePct,
                    attemptState.GradedAtUtc));
            }

            if (attemptState.Status != AttemptStatus.Submitted)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return GradingPersistenceResult.InvalidState("STATE_INVALID: Only a Submitted attempt can be graded.");
            }

            var effectiveGradedAt = NormalizeUtc(gradedAtUtc ?? DateTime.UtcNow);

            var updatedRows = await _dbContext.Attempts
                .Where(attempt => attempt.AttemptId == attemptId && attempt.Status == AttemptStatus.Submitted)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(attempt => attempt.Status, AttemptStatus.Graded)
                        .SetProperty(attempt => attempt.CorrectCount, correctCount)
                        .SetProperty(attempt => attempt.TotalCount, totalCount)
                        .SetProperty(attempt => attempt.ScorePct, normalizedScore)
                        .SetProperty(attempt => attempt.GradedAtUtc, effectiveGradedAt),
                    cancellationToken);

            if (updatedRows == 0)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                var existing = await LoadGradedSnapshotAsync(attemptId, cancellationToken);
                return existing is not null
                    ? GradingPersistenceResult.AlreadyGraded(existing)
                    : GradingPersistenceResult.InvalidState("STATE_INVALID: Attempt is not in Submitted state.");
            }

            await transaction.CommitAsync(cancellationToken);
            return GradingPersistenceResult.Graded(
                new GradedAttemptSnapshot(attemptId, correctCount, totalCount, normalizedScore, effectiveGradedAt));
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            _dbContext.ChangeTracker.Clear();
            throw;
        }
    }

    private async Task<GradedAttemptSnapshot?> LoadGradedSnapshotAsync(int attemptId, CancellationToken cancellationToken)
    {
        var row = await _dbContext.Attempts
            .AsNoTracking()
            .Where(attempt => attempt.AttemptId == attemptId && attempt.Status == AttemptStatus.Graded)
            .Select(attempt => new
            {
                attempt.AttemptId,
                attempt.CorrectCount,
                attempt.TotalCount,
                attempt.ScorePct,
                attempt.GradedAtUtc
            })
            .SingleOrDefaultAsync(cancellationToken);

        return row is null
            ? null
            : BuildSnapshot(row.AttemptId, row.CorrectCount, row.TotalCount, row.ScorePct, row.GradedAtUtc);
    }

    private static GradedAttemptSnapshot BuildSnapshot(
        int attemptId,
        int? correctCount,
        int? totalCount,
        decimal? scorePct,
        DateTime? gradedAtUtc)
        => new(
            attemptId,
            correctCount ?? 0,
            totalCount ?? 0,
            scorePct ?? 0m,
            gradedAtUtc ?? DateTime.MinValue);

    private static DateTime NormalizeUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }
}
