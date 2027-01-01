namespace OnlineQuiz.Application.Features.Quizzes.AddQuestion;

public interface IAddQuestionUseCase
{
    Task<AddQuestionResult> ExecuteAsync(
        AddQuestionCommand command,
        CancellationToken cancellationToken = default);
}
