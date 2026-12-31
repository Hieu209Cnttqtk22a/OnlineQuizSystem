using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfQuizRepository : IQuizRepository
{
    private readonly QuizDbContext _dbContext;

    public EfQuizRepository(QuizDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<Quiz> AddAsync(Quiz quiz, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(quiz);

        var entry = _dbContext.Quizzes.Add(quiz);
        try
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
            return quiz;
        }
        catch
        {
            entry.State = EntityState.Detached;
            throw;
        }
    }

    public async Task<Quiz?> GetByIdAsync(int quizId, CancellationToken cancellationToken = default)
    {
        if (quizId <= 0)
        {
            return null;
        }

        return await _dbContext.Quizzes
            .AsNoTracking()
            .SingleOrDefaultAsync(quiz => quiz.QuizId == quizId, cancellationToken);
    }

    public async Task<IReadOnlyList<Quiz>> GetByTeacherIdAsync(int teacherId, CancellationToken cancellationToken = default)
    {
        if (teacherId <= 0)
        {
            return Array.Empty<Quiz>();
        }

        return await _dbContext.Quizzes
            .AsNoTracking()
            .Where(quiz => quiz.TeacherId == teacherId)
            .OrderByDescending(quiz => quiz.CreatedAtUtc)
            .ThenByDescending(quiz => quiz.QuizId)
            .ToListAsync(cancellationToken);
    }
}
