namespace OnlineQuizSystem.Services.Abstractions;

public static class QuizStatusNames
{
    public const string Draft = "Draft";
    public const string Published = "Published";
}

public static class AttemptStatusNames
{
    public const string InProgress = "In Progress";
    public const string Submitted = "Submitted";
    public const string Graded = "Graded";
}

public sealed record TeacherQuizSummaryItem(
    int QuizId,
    string Title,
    string Status,
    int QuestionCount,
    DateTimeOffset UpdatedAtUtc);

public sealed record TeacherDashboardData(
    IReadOnlyList<TeacherQuizSummaryItem> Quizzes,
    int TotalQuizzes,
    int PublishedQuizzes,
    int DraftQuizzes,
    int TotalStudentAttempts);

public sealed record CreateDraftQuizUiResult(
    bool Succeeded,
    int? QuizId,
    string? ErrorMessage)
{
    public static CreateDraftQuizUiResult Success(int quizId) => new(true, quizId, null);
    public static CreateDraftQuizUiResult Failure(string errorMessage) => new(false, null, errorMessage);
}

public enum TeacherMutationFailureKind
{
    None = 0,
    NotFound = 1,
    Validation = 2,
    Locked = 3
}

public sealed record TeacherChoiceItem(
    int ChoiceId,
    string Label,
    string ChoiceText,
    bool IsCorrect);

public sealed record TeacherQuestionItem(
    int QuestionId,
    int QuestionNo,
    string Stem,
    IReadOnlyList<TeacherChoiceItem> Choices);

public sealed record TeacherQuizDetail(
    int QuizId,
    string Title,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset UpdatedAtUtc,
    DateTimeOffset? PublishedAtUtc,
    IReadOnlyList<TeacherQuestionItem> Questions);

public sealed record AddMcqQuestionRequest(
    string Stem,
    string OptionA,
    string OptionB,
    string OptionC,
    string OptionD,
    string CorrectLabel);

public sealed record TeacherMutationUiResult(
    bool Succeeded,
    TeacherMutationFailureKind FailureKind,
    string? ErrorMessage,
    int? ResourceId = null)
{
    public static TeacherMutationUiResult Success(int? resourceId = null)
        => new(true, TeacherMutationFailureKind.None, null, resourceId);

    public static TeacherMutationUiResult NotFound()
        => new(false, TeacherMutationFailureKind.NotFound, "Quiz not found.");

    public static TeacherMutationUiResult Validation(string message)
        => new(false, TeacherMutationFailureKind.Validation, message);

    public static TeacherMutationUiResult Locked(string message)
        => new(false, TeacherMutationFailureKind.Locked, message);
}

public sealed record PublishReadinessResult(
    TeacherQuizDetail Quiz,
    bool CanPublish,
    IReadOnlyList<string> ValidationIssues);

public sealed record PublishQuizUiResult(
    bool Succeeded,
    TeacherMutationFailureKind FailureKind,
    IReadOnlyList<string> ValidationIssues,
    string? ErrorMessage)
{
    public static PublishQuizUiResult Success()
        => new(true, TeacherMutationFailureKind.None, Array.Empty<string>(), null);

    public static PublishQuizUiResult NotFound()
        => new(false, TeacherMutationFailureKind.NotFound, Array.Empty<string>(), "Quiz not found.");

    public static PublishQuizUiResult Locked(string message)
        => new(false, TeacherMutationFailureKind.Locked, Array.Empty<string>(), message);

    public static PublishQuizUiResult Invalid(IReadOnlyList<string> issues)
        => new(false, TeacherMutationFailureKind.Validation, issues, issues.FirstOrDefault() ?? "Quiz is not ready to publish.");
}

public sealed record TeacherQuestionEditContext(
    int QuizId,
    string QuizTitle,
    string QuizStatus,
    TeacherQuestionItem Question);

public sealed record UpdateDraftQuestionRequest(
    string Stem,
    string OptionA,
    string OptionB,
    string OptionC,
    string OptionD,
    string CorrectLabel);

public sealed record TeacherPublishedQuizOption(
    int QuizId,
    string Title);

public sealed record TeacherClassAttemptRow(
    int AttemptId,
    int QuizId,
    string QuizTitle,
    string StudentUsername,
    string StudentFullName,
    int CorrectCount,
    int TotalCount,
    decimal ScorePct,
    DateTimeOffset GradedAtUtc);

public sealed record TeacherClassResultsData(
    int? SelectedQuizId,
    string? SelectedQuizTitle,
    IReadOnlyList<TeacherPublishedQuizOption> PublishedQuizzes,
    IReadOnlyList<TeacherClassAttemptRow> Attempts,
    decimal? AverageScorePct);

public interface ITeacherQuizUiService
{
    Task<TeacherDashboardData> GetTeacherDashboardAsync(
        int teacherId,
        string? statusFilter = null,
        string? searchQuery = null,
        CancellationToken cancellationToken = default);

    Task<CreateDraftQuizUiResult> CreateDraftQuizAsync(
        int teacherId,
        string title,
        CancellationToken cancellationToken = default);

    Task<TeacherQuizDetail?> GetTeacherQuizDetailAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default);

    Task<TeacherMutationUiResult> AddMcqQuestionAsync(
        int teacherId,
        int quizId,
        AddMcqQuestionRequest request,
        CancellationToken cancellationToken = default);

    Task<PublishReadinessResult?> GetPublishReadinessAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default);

    Task<PublishQuizUiResult> PublishQuizAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default);

    Task<TeacherQuestionEditContext?> GetTeacherQuestionForEditAsync(
        int teacherId,
        int quizId,
        int questionId,
        CancellationToken cancellationToken = default);

    Task<TeacherMutationUiResult> UpdateDraftQuestionAsync(
        int teacherId,
        int quizId,
        int questionId,
        UpdateDraftQuestionRequest request,
        CancellationToken cancellationToken = default);

    Task<TeacherClassResultsData?> GetTeacherClassResultsAsync(
        int teacherId,
        int? quizId,
        CancellationToken cancellationToken = default);
}
