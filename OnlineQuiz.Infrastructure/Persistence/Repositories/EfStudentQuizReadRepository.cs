using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Contracts.Student;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfStudentQuizReadRepository : IStudentQuizReadRepository
{
    private readonly QuizDbContext _dbContext;

    public EfStudentQuizReadRepository(QuizDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<IReadOnlyList<PublishedQuizSummaryDto>> ListPublishedQuizzesAsync(
        CancellationToken cancellationToken = default)
    {
        return await _dbContext.Quizzes
            .AsNoTracking()
            .Where(quiz => quiz.Status == QuizStatus.Published)
            .OrderByDescending(quiz => quiz.PublishedAtUtc)
            .ThenByDescending(quiz => quiz.QuizId)
            .Select(quiz => new PublishedQuizSummaryDto(
                quiz.QuizId,
                quiz.Title,
                quiz.Questions.Count,
                quiz.PublishedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<StudentQuizDetailDto?> GetPublishedQuizDetailAsync(
        int quizId,
        CancellationToken cancellationToken = default)
    {
        if (quizId <= 0)
        {
            return null;
        }

        var quizHeader = await _dbContext.Quizzes
            .AsNoTracking()
            .Where(quiz => quiz.QuizId == quizId && quiz.Status == QuizStatus.Published)
            .Select(quiz => new
            {
                quiz.QuizId,
                quiz.Title,
                quiz.PublishedAtUtc
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (quizHeader is null)
        {
            return null;
        }

        var questions = await _dbContext.Questions
            .AsNoTracking()
            .Where(question => question.QuizId == quizId
                && question.Quiz != null
                && question.Quiz.Status == QuizStatus.Published)
            .OrderBy(question => question.QuestionNo)
            .Select(question => new
            {
                question.QuestionId,
                question.QuestionNo,
                question.Stem,
                Choices = question.Choices
                    .OrderBy(choice => choice.Label)
                    .Select(choice => new StudentChoiceDto(
                        choice.ChoiceId,
                        choice.Label,
                        choice.ChoiceText))
                    .ToList()
            })
            .ToListAsync(cancellationToken);

        var questionDtos = questions
            .Select(question => new StudentQuestionDto(
                question.QuestionId,
                question.QuestionNo,
                question.Stem,
                question.Choices))
            .ToList();

        return new StudentQuizDetailDto(
            quizHeader.QuizId,
            quizHeader.Title,
            quizHeader.PublishedAtUtc,
            questionDtos);
    }
}
