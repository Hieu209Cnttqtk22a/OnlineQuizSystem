using OnlineQuiz.Application.Abstractions;

namespace OnlineQuiz.Application.Features.Authentication.SignIn;

public sealed class SignInUseCase : ISignInUseCase
{
    private readonly IUserRepository _userRepository;
    private readonly IPasswordVerifier _passwordVerifier;

    public SignInUseCase(IUserRepository userRepository, IPasswordVerifier passwordVerifier)
    {
        _userRepository = userRepository;
        _passwordVerifier = passwordVerifier;
    }

    public async Task<SignInResult> ExecuteAsync(SignInCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var username = command.Username?.Trim() ?? string.Empty;
        if (username.Length == 0 || string.IsNullOrEmpty(command.Password))
        {
            return SignInResult.Failure();
        }

        var user = await _userRepository.FindByUsernameAsync(username, cancellationToken);
        if (user is null || !Enum.IsDefined(user.Role))
        {
            return SignInResult.Failure();
        }

        if (!_passwordVerifier.VerifyPassword(user.Username, user.PasswordHash, command.Password))
        {
            return SignInResult.Failure();
        }

        return SignInResult.Success(user.UserId, user.Username, user.FullName, user.Role.ToString());
    }
}
