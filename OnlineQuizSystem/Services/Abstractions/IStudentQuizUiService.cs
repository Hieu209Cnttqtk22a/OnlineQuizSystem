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

public sealed record StudentTakeSession(
    int QuizId,
    string QuizTitle,
    int? ActiveAttemptId,
    string? AttemptStatus,
    IReadOnlyList<StudentQuestionItem> Questions,
    IReadOnlyDictionary<int, int> SavedAnswers);

public enum StudentAttemptFailureKind
{
    None = 0,
    NotFound = 1,
    Validation = 2,
    Conflict = 3
}

public sealed record StartAttemptUiResult(
    bool Succeeded,
    StudentAttemptFailureKind FailureKind,
    int? AttemptId,
    string? ErrorMessage)
{
    public static StartAttemptUiResult Success(int attemptId)
        => new(true, StudentAttemptFailureKind.None, attemptId, null);

    public static StartAttemptUiResult NotFound()
        => new(false, StudentAttemptFailureKind.NotFound, null, "Quiz not found.");
}

public sealed record SubmitAttemptUiResult(
    bool Succeeded,
    StudentAttemptFailureKind FailureKind,
    int? AttemptId,
    string? ErrorMessage)
{
    public static SubmitAttemptUiResult Success(int attemptId)
        => new(true, StudentAttemptFailureKind.None, attemptId, null);

    public static SubmitAttemptUiResult NotFound()
        => new(false, StudentAttemptFailureKind.NotFound, null, "Attempt not found.");

    public static SubmitAttemptUiResult Validation(string message)
        => new(false, StudentAttemptFailureKind.Validation, null, message);

    public static SubmitAttemptUiResult Conflict(string message, int? attemptId = null)
        => new(false, StudentAttemptFailureKind.Conflict, attemptId, message);
}

public sealed record StudentSubmissionConfirmation(
    int AttemptId,
    int QuizId,
    string QuizTitle,
    string Status,
    int AnsweredCount,
    int TotalQuestions,
    DateTimeOffset SubmittedAtUtc);

public sealed record GradeAttemptUiResult(
    bool Succeeded,
    StudentAttemptFailureKind FailureKind,
    int? AttemptId,
    string? ErrorMessage)
{
    public static GradeAttemptUiResult Success(int attemptId)
        => new(true, StudentAttemptFailureKind.None, attemptId, null);

    public static GradeAttemptUiResult NotFound()
        => new(false, StudentAttemptFailureKind.NotFound, null, "Attempt not found.");

    public static GradeAttemptUiResult Conflict(string message)
        => new(false, StudentAttemptFailureKind.Conflict, null, message);

    public static GradeAttemptUiResult TransientFailure(string message)
        => new(false, StudentAttemptFailureKind.Validation, null, message);
}

public sealed record StudentAttemptResultItem(
    int AttemptId,
    int QuizId,
    string QuizTitle,
    string Status,
    int CorrectCount,
    int TotalCount,
    decimal ScorePct,
    DateTimeOffset? SubmittedAtUtc,
    DateTimeOffset GradedAtUtc);

public interface IStudentQuizUiService
{
    Task<IReadOnlyList<StudentQuizCatalogItem>> GetPublishedCatalogAsync(
        int studentId,
        CancellationToken cancellationToken = default);

    Task<StudentQuizDetail?> GetPublishedQuizDetailAsync(
        int studentId,
        int quizId,
        CancellationToken cancellationToken = default);

    Task<StudentTakeSession?> GetTakeSessionAsync(
        int studentId,
        int quizId,
        CancellationToken cancellationToken = default);

    Task<StartAttemptUiResult> StartOrResumeAttemptAsync(
        int studentId,
        string studentUsername,
        string studentFullName,
        int quizId,
        CancellationToken cancellationToken = default);

    Task<SubmitAttemptUiResult> SubmitAttemptAsync(
        int studentId,
        int quizId,
        int attemptId,
        IReadOnlyDictionary<int, int> selectedChoicesByQuestionId,
        CancellationToken cancellationToken = default);

    Task<StudentSubmissionConfirmation?> GetSubmittedConfirmationAsync(
        int studentId,
        int attemptId,
        CancellationToken cancellationToken = default);

    Task<GradeAttemptUiResult> GradeSubmittedAttemptAsync(
        int studentId,
        int attemptId,
        CancellationToken cancellationToken = default);

    Task<StudentAttemptResultItem?> GetStudentAttemptResultAsync(
        int studentId,
        int attemptId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentAttemptResultItem>> GetStudentAttemptHistoryAsync(
        int studentId,
        CancellationToken cancellationToken = default);
}
