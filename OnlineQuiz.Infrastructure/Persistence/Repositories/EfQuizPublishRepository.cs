using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfQuizPublishRepository : IQuizPublishRepository
{
    private readonly QuizDbContext _dbContext;

    public EfQuizPublishRepository(QuizDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<Quiz?> GetQuizWithQuestionsAsync(
        int quizId,
        CancellationToken cancellationToken = default)
    {
        if (quizId <= 0)
        {
            return null;
        }

        return await _dbContext.Quizzes
            .AsNoTracking()
            .Include(quiz => quiz.Questions)
            .ThenInclude(question => question.Choices)
            .SingleOrDefaultAsync(quiz => quiz.QuizId == quizId, cancellationToken);
    }

    public async Task<bool> MarkPublishedAsync(
        int teacherId,
        int quizId,
        DateTime publishedAtUtc,
        CancellationToken cancellationToken = default)
    {
        if (teacherId <= 0 || quizId <= 0)
        {
            return false;
        }

        var affected = await _dbContext.Quizzes
            .Where(quiz => quiz.QuizId == quizId
                && quiz.TeacherId == teacherId
                && quiz.Status == QuizStatus.Draft)
            .ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(quiz => quiz.Status, QuizStatus.Published)
                    .SetProperty(quiz => quiz.PublishedAtUtc, publishedAtUtc),
                cancellationToken);

        return affected == 1;
    }
}
