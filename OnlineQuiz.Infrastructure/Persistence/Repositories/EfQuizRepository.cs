using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfQuizRepository : IQuizRepository
{
    private readonly QuizDbContext _dbContext;

    public EfQuizRepository(QuizDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<int> AddAsync(Quiz quiz, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(quiz);

        _dbContext.Quizzes.Add(quiz);
        await _dbContext.SaveChangesAsync(cancellationToken);
        return quiz.QuizId;
    }
}
