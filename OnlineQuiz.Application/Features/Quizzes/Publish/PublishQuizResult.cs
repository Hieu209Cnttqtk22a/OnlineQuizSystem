using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Application.Features.Quizzes.Publish;

public sealed record PublishQuizResult(
    bool Succeeded,
    PublishQuizFailureReason FailureReason,
    int? QuizId,
    string? Title,
    QuizStatus? Status,
    DateTime? PublishedAtUtc,
    string? ErrorMessage)
{
    public const string ForbiddenMessage = "Only the owning teacher can publish this quiz.";
    public const string QuizNotFoundMessage = "Quiz was not found.";
    public const string AlreadyPublishedMessage = "Quiz is already Published.";
    public const string InvalidQuizMessage = "Quiz must contain at least 1 complete question with 4 choices (A-D) and exactly 1 correct choice before publishing.";

    public static PublishQuizResult Success(int quizId, string title, DateTime publishedAtUtc)
        => new(true, PublishQuizFailureReason.None, quizId, title, QuizStatus.Published, publishedAtUtc, null);

    public static PublishQuizResult InvalidQuiz(string? errorMessage = null)
        => new(
            false,
            PublishQuizFailureReason.InvalidQuiz,
            null,
            null,
            null,
            null,
            string.IsNullOrWhiteSpace(errorMessage) ? InvalidQuizMessage : errorMessage);

    public static PublishQuizResult Forbidden(string? errorMessage = null)
        => new(
            false,
            PublishQuizFailureReason.Forbidden,
            null,
            null,
            null,
            null,
            string.IsNullOrWhiteSpace(errorMessage) ? ForbiddenMessage : errorMessage);

    public static PublishQuizResult QuizNotFound(string? errorMessage = null)
        => new(
            false,
            PublishQuizFailureReason.QuizNotFound,
            null,
            null,
            null,
            null,
            string.IsNullOrWhiteSpace(errorMessage) ? QuizNotFoundMessage : errorMessage);

    public static PublishQuizResult AlreadyPublished(string? errorMessage = null)
        => new(
            false,
            PublishQuizFailureReason.AlreadyPublished,
            null,
            null,
            null,
            null,
            string.IsNullOrWhiteSpace(errorMessage) ? AlreadyPublishedMessage : errorMessage);
}
