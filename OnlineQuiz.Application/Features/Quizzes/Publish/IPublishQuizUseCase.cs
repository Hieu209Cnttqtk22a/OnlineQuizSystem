namespace OnlineQuiz.Application.Features.Quizzes.Publish;

public interface IPublishQuizUseCase
{
    Task<PublishQuizResult> ExecuteAsync(
        PublishQuizCommand command,
        CancellationToken cancellationToken = default);
}
