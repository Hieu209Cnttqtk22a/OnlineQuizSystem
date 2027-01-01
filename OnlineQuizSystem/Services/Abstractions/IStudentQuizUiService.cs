namespace OnlineQuizSystem.Services.Abstractions;

/// <summary>
/// Strictly Student-safe read models. Answer-key / IsCorrect fields are intentionally absent.
/// </summary>
public sealed record StudentQuizCatalogItem(
    int QuizId,
    string Title,
    int QuestionCount,
    DateTimeOffset? PublishedAtUtc,
    bool HasActiveAttempt);

public sealed record StudentChoiceItem(
    int ChoiceId,
    string Label,
    string ChoiceText);

public sealed record StudentQuestionItem(
    int QuestionId,
    int QuestionNo,
    string Stem,
    IReadOnlyList<StudentChoiceItem> Choices);

public sealed record StudentQuizDetail(
    int QuizId,
    string Title,
    int QuestionCount,
    DateTimeOffset? PublishedAtUtc,
    bool HasActiveAttempt,
    int? ActiveAttemptId);

public interface IStudentQuizUiService
{
    Task<IReadOnlyList<StudentQuizCatalogItem>> GetPublishedCatalogAsync(
        int studentId,
        CancellationToken cancellationToken = default);

    Task<StudentQuizDetail?> GetPublishedQuizDetailAsync(
        int studentId,
        int quizId,
        CancellationToken cancellationToken = default);
}
