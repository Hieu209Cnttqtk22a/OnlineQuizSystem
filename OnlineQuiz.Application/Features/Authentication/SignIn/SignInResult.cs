namespace OnlineQuiz.Application.Features.Authentication.SignIn;

public sealed record SignInResult(
    bool Succeeded,
    int UserId,
    string Username,
    string FullName,
    string Role,
    string? ErrorMessage)
{
    public const string InvalidCredentialsMessage = "The username or password is incorrect.";

    public static SignInResult Success(int userId, string username, string fullName, string role)
        => new(true, userId, username, fullName, role, null);

    public static SignInResult Failure()
        => new(false, 0, string.Empty, string.Empty, string.Empty, InvalidCredentialsMessage);
}
