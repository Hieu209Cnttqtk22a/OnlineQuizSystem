using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Tests.Fakes;

internal sealed class FakeUserRepository : IUserRepository
{
    public Dictionary<string, User> UsersByUsername { get; } = new(StringComparer.Ordinal);

    public Dictionary<int, User> UsersById { get; } = new();

    public int LookupCount { get; private set; }

    public int FindByIdCount { get; private set; }

    public Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default)
    {
        LookupCount++;
        UsersByUsername.TryGetValue(username, out var user);
        return Task.FromResult(user);
    }

    public Task<User?> FindByIdAsync(int userId, CancellationToken cancellationToken = default)
    {
        FindByIdCount++;
        UsersById.TryGetValue(userId, out var user);
        return Task.FromResult(user);
    }
}

internal sealed class FakePasswordVerifier : IPasswordVerifier
{
    public Func<string, string, string, bool> Handler { get; set; } = (_, _, _) => false;

    public int VerifyCount { get; private set; }

    public string? LastUsername { get; private set; }

    public string? LastPasswordHash { get; private set; }

    public bool VerifyPassword(string username, string passwordHash, string providedPassword)
    {
        VerifyCount++;
        LastUsername = username;
        LastPasswordHash = passwordHash;
        return Handler(username, passwordHash, providedPassword);
    }
}
