using Microsoft.AspNetCore.Identity;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Web;

namespace OnlineQuizSystem.Services.InMemory;

public sealed class InMemoryAuthUiGateway : IAuthUiGateway
{
    public const string DefaultDemoPassword = "Demo@123";

    private sealed record StoredAccount(
        int UserId,
        string Username,
        string FullName,
        string Role,
        string PasswordHash);

    private readonly PasswordHasher<string> _passwordHasher = new();
    private readonly Dictionary<string, StoredAccount> _accountsByUsername;
    private readonly IReadOnlyList<AuthUiDemoHint> _demoHints;

    public InMemoryAuthUiGateway()
    {
        var seed = new[]
        {
            (1, "teacher1", "Dr. Maya Chen", QuizRoles.Teacher),
            (2, "teacher2", "Prof. Daniel Park", QuizRoles.Teacher),
            (3, "student1", "Alex Rivera", QuizRoles.Student),
            (4, "student2", "Jordan Lee", QuizRoles.Student)
        };

        _accountsByUsername = new Dictionary<string, StoredAccount>(StringComparer.OrdinalIgnoreCase);
        var hints = new List<AuthUiDemoHint>(seed.Length);

        foreach (var (id, username, fullName, role) in seed)
        {
            var hash = _passwordHasher.HashPassword(username, DefaultDemoPassword);
            _accountsByUsername[username] = new StoredAccount(id, username, fullName, role, hash);
            hints.Add(new AuthUiDemoHint(username, fullName, role));
        }

        _demoHints = hints;
    }

    public Task<AuthUiVerificationResult> VerifyCredentialsAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var trimmedUsername = username?.Trim() ?? string.Empty;
        if (string.IsNullOrEmpty(trimmedUsername) || string.IsNullOrEmpty(password))
        {
            return Task.FromResult(AuthUiVerificationResult.Failure());
        }

        if (!_accountsByUsername.TryGetValue(trimmedUsername, out var stored))
        {
            return Task.FromResult(AuthUiVerificationResult.Failure());
        }

        var verification = _passwordHasher.VerifyHashedPassword(stored.Username, stored.PasswordHash, password);
        if (verification == PasswordVerificationResult.Failed)
        {
            return Task.FromResult(AuthUiVerificationResult.Failure());
        }

        if (stored.Role is not (QuizRoles.Teacher or QuizRoles.Student))
        {
            return Task.FromResult(AuthUiVerificationResult.Failure());
        }

        var info = new AuthUiAccountInfo(stored.UserId, stored.Username, stored.FullName, stored.Role);
        return Task.FromResult(AuthUiVerificationResult.Success(info));
    }

    public IReadOnlyList<AuthUiDemoHint> GetDevelopmentDemoAccounts() => _demoHints;
}
