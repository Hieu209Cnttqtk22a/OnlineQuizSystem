namespace OnlineQuiz.Application.Features.Quizzes.CreateDraft;

public interface ICreateDraftQuizUseCase
{
    Task<CreateDraftQuizResult> ExecuteAsync(
        CreateDraftQuizCommand command,
        CancellationToken cancellationToken = default);
}
