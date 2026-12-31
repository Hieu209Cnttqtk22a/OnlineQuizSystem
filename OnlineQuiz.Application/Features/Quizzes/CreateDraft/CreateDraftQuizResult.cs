using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Application.Features.Quizzes.CreateDraft;

public sealed record CreateDraftQuizResult(
    bool Succeeded,
    CreateDraftQuizFailureReason FailureReason,
    int? QuizId,
    int? TeacherId,
    string Title,
    QuizStatus? Status,
    DateTime? CreatedAtUtc,
    string? ErrorMessage)
{
    public const string EmptyTitleMessage = "Quiz title must contain at least 1 character after trimming.";
    public const string TitleTooLongMessage = "Quiz title must not exceed 200 characters.";
    public const string ForbiddenMessage = "Only authenticated teachers can create draft quizzes.";

    public static CreateDraftQuizResult Success(
        int quizId,
        int teacherId,
        string title,
        QuizStatus status,
        DateTime createdAtUtc)
        => new(true, CreateDraftQuizFailureReason.None, quizId, teacherId, title, status, createdAtUtc, null);

    public static CreateDraftQuizResult ValidationFailure(string? errorMessage = null)
        => new(
            false,
            CreateDraftQuizFailureReason.ValidationFailed,
            null,
            null,
            string.Empty,
            null,
            null,
            string.IsNullOrWhiteSpace(errorMessage) ? EmptyTitleMessage : errorMessage);

    public static CreateDraftQuizResult Forbidden(string? errorMessage = null)
        => new(
            false,
            CreateDraftQuizFailureReason.Forbidden,
            null,
            null,
            string.Empty,
            null,
            null,
            string.IsNullOrWhiteSpace(errorMessage) ? ForbiddenMessage : errorMessage);
}
