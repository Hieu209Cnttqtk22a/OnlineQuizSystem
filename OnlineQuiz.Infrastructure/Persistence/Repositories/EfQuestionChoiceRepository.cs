using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfQuestionChoiceRepository : IQuestionChoiceRepository
{
    private static readonly ChoiceLabel[] RequiredLabels =
    [
        ChoiceLabel.A,
        ChoiceLabel.B,
        ChoiceLabel.C,
        ChoiceLabel.D
    ];

    private readonly QuizDbContext _dbContext;

    public EfQuestionChoiceRepository(QuizDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<Question> AddQuestionWithChoicesAsync(
        int teacherId,
        Question question,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(question);

        if (teacherId <= 0)
        {
            throw new UnauthorizedAccessException("Teacher identity is required to add questions.");
        }

        ValidateCompleteFourChoices(question);

        await using var transaction = await _dbContext.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var quizStatus = await _dbContext.Quizzes
                .AsNoTracking()
                .Where(quiz => quiz.QuizId == question.QuizId
                    && quiz.TeacherId == teacherId
                    && quiz.Teacher != null
                    && quiz.Teacher.Role == UserRole.Teacher)
                .Select(quiz => (QuizStatus?)quiz.Status)
                .SingleOrDefaultAsync(cancellationToken);

            if (quizStatus is null)
            {
                throw new UnauthorizedAccessException("Teacher does not own the target quiz.");
            }

            if (quizStatus.Value != QuizStatus.Draft)
            {
                throw new InvalidOperationException("Cannot add questions to a Published quiz.");
            }

            _dbContext.Questions.Add(question);
            await _dbContext.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);

            return question;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            _dbContext.ChangeTracker.Clear();
            throw;
        }
    }

    public async Task<IReadOnlyList<Question>> GetOwnedQuizQuestionsAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        if (teacherId <= 0 || quizId <= 0)
        {
            return Array.Empty<Question>();
        }

        var questions = await _dbContext.Questions
            .AsNoTracking()
            .Include(question => question.Choices.OrderBy(choice => choice.Label))
            .Where(question => question.QuizId == quizId
                && question.Quiz != null
                && question.Quiz.TeacherId == teacherId
                && question.Quiz.Teacher != null
                && question.Quiz.Teacher.Role == UserRole.Teacher)
            .OrderBy(question => question.QuestionNo)
            .ToListAsync(cancellationToken);

        return questions;
    }

    public async Task<int> GetNextQuestionNoAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        if (teacherId <= 0 || quizId <= 0)
        {
            throw new UnauthorizedAccessException("Teacher does not own the target quiz.");
        }

        var ownsQuiz = await _dbContext.Quizzes
            .AsNoTracking()
            .AnyAsync(
                quiz => quiz.QuizId == quizId
                    && quiz.TeacherId == teacherId
                    && quiz.Teacher != null
                    && quiz.Teacher.Role == UserRole.Teacher,
                cancellationToken);

        if (!ownsQuiz)
        {
            throw new UnauthorizedAccessException("Teacher does not own the target quiz.");
        }

        var maxQuestionNo = await _dbContext.Questions
            .AsNoTracking()
            .Where(question => question.QuizId == quizId)
            .Select(question => (int?)question.QuestionNo)
            .MaxAsync(cancellationToken);

        return (maxQuestionNo ?? 0) + 1;
    }

    private static void ValidateCompleteFourChoices(Question question)
    {
        if (question.Choices.Count != RequiredLabels.Length)
        {
            throw new ArgumentException("A question must include exactly 4 choices (A-D).", nameof(question));
        }

        var labels = question.Choices
            .Select(choice => choice.Label)
            .OrderBy(label => label)
            .ToArray();

        if (!labels.SequenceEqual(RequiredLabels))
        {
            throw new ArgumentException("Question choices must cover labels A, B, C, and D exactly once.", nameof(question));
        }

        if (question.Choices.Count(choice => choice.IsCorrect) != 1)
        {
            throw new ArgumentException("Question must have exactly 1 correct choice.", nameof(question));
        }
    }
}
