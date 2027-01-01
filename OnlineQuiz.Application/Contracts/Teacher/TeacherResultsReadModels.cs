namespace OnlineQuiz.Application.Contracts.Teacher;

public sealed record TeacherQuizAttemptResultRowDto(
    int AttemptId,
    int QuizId,
    string QuizTitle,
    int StudentId,
    string StudentUsername,
    string StudentFullName,
    int CorrectCount,
    int TotalCount,
    decimal ScorePct,
    DateTime? SubmittedAtUtc,
    DateTime GradedAtUtc);

public enum TeacherQuizResultsQueryStatus
{
    Found = 1,
    NotFound = 2,
    Forbidden = 3,
    QuizNotPublished = 4
}

public sealed record TeacherQuizResultsQueryResult
{
    private TeacherQuizResultsQueryResult(
        TeacherQuizResultsQueryStatus status,
        int? quizId,
        string? quizTitle,
        IReadOnlyList<TeacherQuizAttemptResultRowDto> attempts)
    {
        Status = status;
        QuizId = quizId;
        QuizTitle = quizTitle;
        Attempts = attempts;
    }

    public TeacherQuizResultsQueryStatus Status { get; }

    public int? QuizId { get; }

    public string? QuizTitle { get; }

    public IReadOnlyList<TeacherQuizAttemptResultRowDto> Attempts { get; }

    public bool Succeeded => Status == TeacherQuizResultsQueryStatus.Found;

    public static TeacherQuizResultsQueryResult Found(
        int quizId,
        string quizTitle,
        IReadOnlyList<TeacherQuizAttemptResultRowDto> attempts)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quizId);
        ArgumentException.ThrowIfNullOrWhiteSpace(quizTitle);
        ArgumentNullException.ThrowIfNull(attempts);

        return new TeacherQuizResultsQueryResult(
            TeacherQuizResultsQueryStatus.Found,
            quizId,
            quizTitle,
            attempts);
    }

    public static TeacherQuizResultsQueryResult NotFound()
        => new(TeacherQuizResultsQueryStatus.NotFound, null, null, Array.Empty<TeacherQuizAttemptResultRowDto>());

    public static TeacherQuizResultsQueryResult Forbidden()
        => new(TeacherQuizResultsQueryStatus.Forbidden, null, null, Array.Empty<TeacherQuizAttemptResultRowDto>());

    public static TeacherQuizResultsQueryResult QuizNotPublished()
        => new(TeacherQuizResultsQueryStatus.QuizNotPublished, null, null, Array.Empty<TeacherQuizAttemptResultRowDto>());
}
