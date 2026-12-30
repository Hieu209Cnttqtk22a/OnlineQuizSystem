using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Infrastructure.Persistence.Seed;

public sealed class DatabaseSeeder
{
    private readonly QuizDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;

    public DatabaseSeeder(QuizDbContext dbContext, IPasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<int> SeedUsersAsync(string demoPassword, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(demoPassword))
        {
            throw new ArgumentException("A seed password is required.", nameof(demoPassword));
        }

        var created = 0;

        foreach (var account in SeedAccounts.Default)
        {
            var exists = await _dbContext.Users
                .AnyAsync(user => user.Username == account.Username, cancellationToken);
            if (exists)
            {
                continue;
            }

            var passwordHash = _passwordHasher.HashPassword(account.Username, demoPassword);
            _dbContext.Users.Add(new User(account.Username, account.FullName, account.Role, passwordHash));
            created++;
        }

        if (created > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }

        return created;
    }
}
