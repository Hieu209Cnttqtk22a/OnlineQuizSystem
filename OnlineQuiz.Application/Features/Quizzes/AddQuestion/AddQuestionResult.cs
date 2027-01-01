using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Application.Features.Quizzes.AddQuestion;

public sealed record AddQuestionResult(
    bool Succeeded,
    AddQuestionFailureReason FailureReason,
    int? QuestionId,
    int? QuizId,
    int? QuestionNo,
    string? Stem,
    string? ErrorMessage)
{
    public const string EmptyStemMessage = "Question stem must contain at least 1 character after trimming.";
    public const string CorrectLabelMessage = "Select exactly 1 correct choice from A, B, C, or D.";
    public const string ForbiddenMessage = "Only the owning teacher can add questions to this quiz.";
    public const string QuizNotFoundMessage = "Quiz was not found.";
    public const string QuizNotDraftMessage = "Questions can only be added to a Draft quiz.";

    public static AddQuestionResult Success(int questionId, int quizId, int questionNo, string stem)
        => new(true, AddQuestionFailureReason.None, questionId, quizId, questionNo, stem, null);

    public static AddQuestionResult ValidationFailure(string? errorMessage = null)
        => new(
            false,
            AddQuestionFailureReason.ValidationFailed,
            null,
            null,
            null,
            null,
            string.IsNullOrWhiteSpace(errorMessage) ? EmptyStemMessage : errorMessage);

    public static AddQuestionResult Forbidden(string? errorMessage = null)
        => new(
            false,
            AddQuestionFailureReason.Forbidden,
            null,
            null,
            null,
            null,
            string.IsNullOrWhiteSpace(errorMessage) ? ForbiddenMessage : errorMessage);

    public static AddQuestionResult QuizNotFound(string? errorMessage = null)
        => new(
            false,
            AddQuestionFailureReason.QuizNotFound,
            null,
            null,
            null,
            null,
            string.IsNullOrWhiteSpace(errorMessage) ? QuizNotFoundMessage : errorMessage);

    public static AddQuestionResult QuizNotDraft(string? errorMessage = null)
        => new(
            false,
            AddQuestionFailureReason.QuizNotDraft,
            null,
            null,
            null,
            null,
            string.IsNullOrWhiteSpace(errorMessage) ? QuizNotDraftMessage : errorMessage);

    public static string ChoiceTextMessage(ChoiceLabel label)
        => $"Choice {label} must contain at least 1 character after trimming.";
}
