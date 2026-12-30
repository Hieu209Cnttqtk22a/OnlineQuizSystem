using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfUserRepository : IUserRepository
{
    private readonly QuizDbContext _dbContext;

    public EfUserRepository(QuizDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        var normalized = username?.Trim() ?? string.Empty;
        if (normalized.Length == 0)
        {
            return null;
        }

        return await _dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(user => user.Username == normalized, cancellationToken);
    }
}
