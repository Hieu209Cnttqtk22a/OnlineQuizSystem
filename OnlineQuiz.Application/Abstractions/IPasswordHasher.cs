namespace OnlineQuiz.Application.Abstractions;

public interface IPasswordHasher
{
    string HashPassword(string username, string password);
}
