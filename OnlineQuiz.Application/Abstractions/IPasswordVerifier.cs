namespace OnlineQuiz.Application.Abstractions;

public interface IPasswordVerifier
{
    bool VerifyPassword(string username, string passwordHash, string providedPassword);
}
