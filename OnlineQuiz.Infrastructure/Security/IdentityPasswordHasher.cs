using Microsoft.AspNetCore.Identity;
using OnlineQuiz.Application.Abstractions;

namespace OnlineQuiz.Infrastructure.Security;

public sealed class IdentityPasswordHasher : IPasswordHasher, IPasswordVerifier
{
    private readonly PasswordHasher<string> _hasher = new();

    public string HashPassword(string username, string password)
    {
        if (string.IsNullOrWhiteSpace(username))
        {
            throw new ArgumentException("Username is required for password hashing.", nameof(username));
        }

        if (string.IsNullOrEmpty(password))
        {
            throw new ArgumentException("Password is required for password hashing.", nameof(password));
        }

        return _hasher.HashPassword(username, password);
    }

    public bool VerifyPassword(string username, string passwordHash, string providedPassword)
    {
        if (string.IsNullOrEmpty(passwordHash) || string.IsNullOrEmpty(providedPassword))
        {
            return false;
        }

        var result = _hasher.VerifyHashedPassword(username ?? string.Empty, passwordHash, providedPassword);
        return result != PasswordVerificationResult.Failed;
    }
}
