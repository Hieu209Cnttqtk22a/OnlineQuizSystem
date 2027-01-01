namespace OnlineQuiz.Application.Contracts.Student;

public sealed record StudentAttemptResultDto(
    int AttemptId,
    int QuizId,
    string QuizTitle,
    int CorrectCount,
    int TotalCount,
    decimal ScorePct,
    DateTime? SubmittedAtUtc,
    DateTime GradedAtUtc);

public sealed record StudentAttemptHistoryItemDto(
    int AttemptId,
    int QuizId,
    string QuizTitle,
    int CorrectCount,
    int TotalCount,
    decimal ScorePct,
    DateTime GradedAtUtc);
