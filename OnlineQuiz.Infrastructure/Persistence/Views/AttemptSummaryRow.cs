using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Views;

public sealed class AttemptSummaryRow
{
    public int AttemptId { get; init; }

    public int QuizId { get; init; }

    public string QuizTitle { get; init; } = string.Empty;

    public QuizStatus QuizStatus { get; init; }

    public int TeacherId { get; init; }

    public int StudentId { get; init; }

    public string StudentUsername { get; init; } = string.Empty;

    public string StudentFullName { get; init; } = string.Empty;

    public AttemptStatus Status { get; init; }

    public int? CorrectCount { get; init; }

    public int? TotalCount { get; init; }

    public decimal? ScorePct { get; init; }

    public DateTime? SubmittedAtUtc { get; init; }

    public DateTime? GradedAtUtc { get; init; }
}
