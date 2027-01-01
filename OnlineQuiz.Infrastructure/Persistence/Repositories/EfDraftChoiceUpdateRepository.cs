using System.Data;
using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Contracts.Teacher;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfDraftChoiceUpdateRepository : IDraftChoiceUpdateRepository
{
    private static readonly ChoiceLabel[] RequiredLabels =
    [
        ChoiceLabel.A,
        ChoiceLabel.B,
        ChoiceLabel.C,
        ChoiceLabel.D
    ];

    private readonly QuizDbContext _dbContext;

    public EfDraftChoiceUpdateRepository(QuizDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<DraftChoiceUpdateResult> UpdateDraftQuestionChoicesAndKeyAsync(
        int teacherId,
        DraftQuestionUpdateRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (teacherId <= 0)
        {
            return DraftChoiceUpdateResult.Forbidden();
        }

        var isTeacher = await _dbContext.Users
            .AsNoTracking()
            .AnyAsync(user => user.UserId == teacherId && user.Role == UserRole.Teacher, cancellationToken);

        if (!isTeacher)
        {
            return DraftChoiceUpdateResult.Forbidden();
        }

        if (request.QuestionId <= 0)
        {
            return DraftChoiceUpdateResult.NotFound();
        }

        if (!Enum.IsDefined(request.CorrectLabel))
        {
            return DraftChoiceUpdateResult.InvalidInput("Correct label must be A, B, C, or D.");
        }

        string? normalizedStem = null;
        if (request.UpdatedStem is not null)
        {
            normalizedStem = request.UpdatedStem.Trim();
            if (normalizedStem.Length < 1)
            {
                return DraftChoiceUpdateResult.InvalidInput("Question stem must contain at least 1 character after trimming.");
            }
        }

        if (request.Choices is null || request.Choices.Count != RequiredLabels.Length)
        {
            return DraftChoiceUpdateResult.InvalidInput("Exactly 4 choices (A-D) are required.");
        }

        var normalizedByLabel = new Dictionary<ChoiceLabel, string>(RequiredLabels.Length);
        foreach (var item in request.Choices)
        {
            if (!Enum.IsDefined(item.Label))
            {
                return DraftChoiceUpdateResult.InvalidInput("Choice label must be A, B, C, or D.");
            }

            var trimmedText = item.ChoiceText?.Trim() ?? string.Empty;
            if (trimmedText.Length < 1)
            {
                return DraftChoiceUpdateResult.InvalidInput($"Choice {item.Label} text cannot be blank.");
            }

            if (!normalizedByLabel.TryAdd(item.Label, trimmedText))
            {
                return DraftChoiceUpdateResult.InvalidInput($"Duplicate choice label '{item.Label}' submitted.");
            }
        }

        if (!RequiredLabels.All(normalizedByLabel.ContainsKey))
        {
            return DraftChoiceUpdateResult.InvalidInput("Choices must cover distinct labels A, B, C, and D.");
        }

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);
        try
        {
            var questionMetadata = await _dbContext.Questions
                .AsNoTracking()
                .Where(question => question.QuestionId == request.QuestionId)
                .Select(question => new
                {
                    question.QuestionId,
                    question.QuizId,
                    TeacherId = question.Quiz!.TeacherId,
                    QuizStatus = question.Quiz!.Status
                })
                .SingleOrDefaultAsync(cancellationToken);

            if (questionMetadata is null)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return DraftChoiceUpdateResult.NotFound();
            }

            if (questionMetadata.TeacherId != teacherId)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return DraftChoiceUpdateResult.Forbidden();
            }

            if (questionMetadata.QuizStatus != QuizStatus.Draft)
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return DraftChoiceUpdateResult.QuizPublishedLocked();
            }

            var existingLabels = await _dbContext.Choices
                .AsNoTracking()
                .Where(choice => choice.QuestionId == request.QuestionId)
                .Select(choice => choice.Label)
                .ToListAsync(cancellationToken);

            if (existingLabels.Count != RequiredLabels.Length
                || !RequiredLabels.All(existingLabels.Contains))
            {
                await transaction.RollbackAsync(CancellationToken.None);
                return DraftChoiceUpdateResult.InvalidInput("Question does not have a complete set of 4 choices (A-D) to update.");
            }

            if (normalizedStem is not null)
            {
                await _dbContext.Questions
                    .Where(question => question.QuestionId == request.QuestionId)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(question => question.Stem, normalizedStem),
                        cancellationToken);
            }

            // Reset existing correct key FIRST to satisfy idx_one_correct_choice_per_question atomically
            await _dbContext.Choices
                .Where(choice => choice.QuestionId == request.QuestionId && choice.IsCorrect)
                .ExecuteUpdateAsync(
                    setters => setters.SetProperty(choice => choice.IsCorrect, false),
                    cancellationToken);

            foreach (var label in RequiredLabels)
            {
                var updatedText = normalizedByLabel[label];
                var isCorrect = label == request.CorrectLabel;

                await _dbContext.Choices
                    .Where(choice => choice.QuestionId == request.QuestionId && choice.Label == label)
                    .ExecuteUpdateAsync(
                        setters => setters
                            .SetProperty(choice => choice.ChoiceText, updatedText)
                            .SetProperty(choice => choice.IsCorrect, isCorrect),
                        cancellationToken);
            }

            await transaction.CommitAsync(cancellationToken);
            return DraftChoiceUpdateResult.Updated(request.QuestionId, request.CorrectLabel);
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            _dbContext.ChangeTracker.Clear();
            throw;
        }
    }
}
