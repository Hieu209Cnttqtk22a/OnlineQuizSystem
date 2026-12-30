namespace OnlineQuiz.Application.Abstractions;

public interface ICurrentUser
{
    bool IsAuthenticated { get; }

    int? UserId { get; }

    string? Username { get; }

    string? Role { get; }
}
