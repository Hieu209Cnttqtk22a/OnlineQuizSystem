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
}
