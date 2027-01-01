using System.Data;
using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Contracts.Student;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfAttemptPersistenceRepository : IAttemptPersistenceRepository
{
    private readonly QuizDbContext _dbContext;

    public EfAttemptPersistenceRepository(QuizDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<AttemptStartResult> StartAttemptAsync(
        int studentId,
        int quizId,
        DateTime? startedAtUtc = null,
        CancellationToken cancellationToken = default)
    {
        if (studentId <= 0)
        {
            return AttemptStartResult.Forbidden();
        }

        var isStudent = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.UserId == studentId && user.Role == UserRole.Student, cancellationToken);

        if (!isStudent)
        {
            return AttemptStartResult.Forbidden();
        }

        if (quizId <= 0)
        {
            return AttemptStartResult.QuizNotPublished();
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var isPublished = await _dbContext.Quizzes
                .AsNoTracking()
                .AnyAsync(quiz => quiz.QuizId == quizId && quiz.Status == QuizStatus.Published, cancellationToken);

            if (!isPublished)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return AttemptStartResult.QuizNotPublished();
            }

            var existingInProgressId = await _dbContext.Attempts
                .AsNoTracking()
                .Where(attempt => attempt.QuizId == quizId
                    && attempt.StudentId == studentId
                    && attempt.Status == AttemptStatus.InProgress)
                .Select(attempt => (int?)attempt.AttemptId)
                .SingleOrDefaultAsync(cancellationToken);

            if (existingInProgressId is not null)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return AttemptStartResult.InProgressAlreadyExists(existingInProgressId.Value);
            }

            var attempt = Attempt.Start(quizId, studentId, startedAtUtc);
            _dbContext.Attempts.Add(attempt);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return AttemptStartResult.Started(attempt.AttemptId);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            _dbContext.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<AttemptSubmitResult> SubmitAnswersAtomicallyAsync(
        int studentId,
        int attemptId,
        IReadOnlyCollection<SelectedAnswerInput> selectedAnswers,
        DateTime? submittedAtUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(selectedAnswers);

        if (studentId <= 0)
        {
            return AttemptSubmitResult.Forbidden();
        }

        var isStudent = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.UserId == studentId && user.Role == UserRole.Student, cancellationToken);

        if (!isStudent)
        {
            return AttemptSubmitResult.Forbidden();
        }

        if (attemptId <= 0)
        {
            return AttemptSubmitResult.NotFound();
        }

        var seenQuestionIds = new HashSet<int>();
        foreach (var answer in selectedAnswers)
        {
            if (answer.QuestionId <= 0 || answer.ChoiceId <= 0)
            {
                return AttemptSubmitResult.InvalidAnswers("QuestionId and ChoiceId must be positive.");
            }

            if (!seenQuestionIds.Add(answer.QuestionId))
            {
                return AttemptSubmitResult.InvalidAnswers($"Duplicate answer submitted for question {answer.QuestionId}.");
            }
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var attemptMetadata = await _dbContext.Attempts
                .AsNoTracking()
                .Where(attempt => attempt.AttemptId == attemptId)
                .Select(attempt => new
                {
                    attempt.AttemptId,
                    attempt.QuizId,
                    attempt.StudentId,
                    attempt.Status
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (attemptMetadata is null)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return AttemptSubmitResult.NotFound();
            }

            if (attemptMetadata.StudentId != studentId)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return AttemptSubmitResult.Forbidden();
            }

            if (attemptMetadata.Status != AttemptStatus.InProgress)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return AttemptSubmitResult.InvalidState("Only an In Progress attempt can be submitted.");
            }

            if (selectedAnswers.Count > 0)
            {
                var validPairs = await _dbContext.Choices
                    .AsNoTracking()
                    .Where(choice => choice.Question != null && choice.Question.QuizId == attemptMetadata.QuizId)
                    .Select(choice => new { choice.QuestionId, choice.ChoiceId })
                    .ToListAsync(cancellationToken);

                var validPairSet = validPairs
                    .Select(pair => (pair.QuestionId, pair.ChoiceId))
                    .ToHashSet();

                foreach (var selected in selectedAnswers)
                {
                    if (!validPairSet.Contains((selected.QuestionId, selected.ChoiceId)))
                    {
                        await transaction.RollbackAsync(CancellationToken.None);
                        return AttemptSubmitResult.InvalidAnswers(
                            $"Choice {selected.ChoiceId} does not belong to Question {selected.QuestionId} in this quiz.");
                    }
                }

                var answerEntities = selectedAnswers
                    .Select(selected => Answer.Create(attemptId, selected.QuestionId, selected.ChoiceId))
                    .ToList();

                _dbContext.Answers.AddRange(answerEntities);
                await _dbContext.SaveChangesAsync(cancellationToken);
            }

            var effectiveSubmittedAt = NormalizeUtc(submittedAtUtc ?? DateTime.UtcNow);

            var updatedRows = await _dbContext.Attempts
                .Where(attempt => attempt.AttemptId == attemptId
                    && attempt.StudentId == studentId
                    && attempt.Status == AttemptStatus.InProgress)
                .ExecuteUpdateAsync(
                    setters => setters
                        .SetProperty(attempt => attempt.Status, AttemptStatus.Submitted)
                        .SetProperty(attempt => attempt.SubmittedAtUtc, effectiveSubmittedAt),
                    cancellationToken);

            if (updatedRows == 0)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                _dbContext.ChangeTracker.Clear();
                return AttemptSubmitResult.InvalidState("Attempt has already been submitted.");
            }

            await transaction.CommitAsync(cancellationToken);
            return AttemptSubmitResult.Submitted(attemptId, selectedAnswers.Count, effectiveSubmittedAt);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            _dbContext.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<Attempt?> FindOwnedAttemptAsync(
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

        return await _dbContext.Attempts
            .AsNoTracking()
            .Include(attempt => attempt.Answers.OrderBy(answer => answer.QuestionId))
            .SingleOrDefaultAsync(
                attempt => attempt.AttemptId == attemptId && attempt.StudentId == studentId,
                cancellationToken);
    }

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
