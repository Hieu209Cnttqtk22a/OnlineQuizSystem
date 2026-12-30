namespace OnlineQuiz.Application.Features.Authentication.SignIn;

public interface ISignInUseCase
{
    Task<SignInResult> ExecuteAsync(SignInCommand command, CancellationToken cancellationToken = default);
}
