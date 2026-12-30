namespace OnlineQuiz.Application.Features.Quizzes.CreateDraft;

public enum CreateDraftQuizError
{
    None = 0,
    Forbidden = 1,
    Validation = 2
}

public sealed record CreateDraftQuizResult(
    bool Succeeded,
    int? QuizId,
    CreateDraftQuizError Error,
    string? ErrorMessage)
{
    public static CreateDraftQuizResult Success(int quizId)
        => new(true, quizId, CreateDraftQuizError.None, null);

    public static CreateDraftQuizResult Forbidden()
        => new(false, null, CreateDraftQuizError.Forbidden, "You must be signed in as a Teacher to create a quiz.");

    public static CreateDraftQuizResult Validation(string message)
        => new(false, null, CreateDraftQuizError.Validation, message);
}
