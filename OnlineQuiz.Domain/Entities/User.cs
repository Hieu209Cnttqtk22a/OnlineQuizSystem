using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Domain.Entities;

public sealed class User
{
    private User()
    {
    }

    public User(string username, string fullName, UserRole role, string passwordHash)
    {
        var trimmedUsername = username?.Trim() ?? string.Empty;
        if (trimmedUsername.Length < 3)
        {
            throw new ArgumentException("Username must contain at least 3 characters after trimming.", nameof(username));
        }

        var trimmedFullName = fullName?.Trim() ?? string.Empty;
        if (trimmedFullName.Length < 1)
        {
            throw new ArgumentException("Full name is required.", nameof(fullName));
        }

        if (!Enum.IsDefined(role))
        {
            throw new ArgumentOutOfRangeException(nameof(role), "Role must be Teacher or Student.");
        }

        if (string.IsNullOrWhiteSpace(passwordHash))
        {
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        }

        Username = trimmedUsername;
        FullName = trimmedFullName;
        Role = role;
        PasswordHash = passwordHash;
    }

    public int UserId { get; private set; }

    public string Username { get; private set; } = string.Empty;

    public string FullName { get; private set; } = string.Empty;

    public UserRole Role { get; private set; }

    public string PasswordHash { get; private set; } = string.Empty;
}
