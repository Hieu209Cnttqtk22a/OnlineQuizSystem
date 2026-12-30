namespace OnlineQuizSystem.Services.Abstractions;

public sealed record AuthUiAccountInfo(
    int UserId,
    string Username,
    string FullName,
    string Role);

public sealed record AuthUiDemoHint(
    string Username,
    string FullName,
    string Role);

public sealed record AuthUiVerificationResult(
    bool Succeeded,
    AuthUiAccountInfo? Account,
    string? ErrorMessage)
{
    public static AuthUiVerificationResult Success(AuthUiAccountInfo account)
        => new(true, account, null);

    public static AuthUiVerificationResult Failure(string message = "The username or password is incorrect.")
        => new(false, null, message);
}

public interface IAuthUiGateway
{
    Task<AuthUiVerificationResult> VerifyCredentialsAsync(
        string username,
        string password,
        CancellationToken cancellationToken = default);

    IReadOnlyList<AuthUiDemoHint> GetDevelopmentDemoAccounts();
}
