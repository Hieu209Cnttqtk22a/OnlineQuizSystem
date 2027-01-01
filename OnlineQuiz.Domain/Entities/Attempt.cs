using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Domain.Entities;

public sealed class Attempt
{
    private readonly List<Answer> _answers = [];

    private Attempt()
    {
    }

    private Attempt(int quizId, int studentId, DateTime startedAtUtc)
    {
        QuizId = quizId;
        StudentId = studentId;
        Status = AttemptStatus.InProgress;
        StartedAtUtc = startedAtUtc;
    }

    public int AttemptId { get; private set; }

    public int QuizId { get; private set; }

    public int StudentId { get; private set; }

    public AttemptStatus Status { get; private set; }

    public int? CorrectCount { get; private set; }

    public int? TotalCount { get; private set; }

    public decimal? ScorePct { get; private set; }

    public DateTime StartedAtUtc { get; private set; }

    public DateTime? SubmittedAtUtc { get; private set; }

    public DateTime? GradedAtUtc { get; private set; }

    public Quiz? Quiz { get; private set; }

    public User? Student { get; private set; }

    public IReadOnlyCollection<Answer> Answers => _answers;

    public static Attempt Start(int quizId, int studentId, DateTime? startedAtUtc = null)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quizId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(studentId);

        var normalizedStarted = startedAtUtc.HasValue
            ? NormalizeUtc(startedAtUtc.Value)
            : DateTime.UtcNow;

        return new Attempt(quizId, studentId, normalizedStarted);
    }

    public void MarkSubmitted(DateTime? submittedAtUtc = null)
    {
        if (Status != AttemptStatus.InProgress)
        {
            throw new InvalidOperationException(
                "STATE_INVALID: Only an In Progress attempt can transition to Submitted.");
        }

        Status = AttemptStatus.Submitted;
        SubmittedAtUtc = submittedAtUtc.HasValue
            ? NormalizeUtc(submittedAtUtc.Value)
            : DateTime.UtcNow;
    }

    public void MarkGraded(int correctCount, int totalCount, decimal scorePct, DateTime? gradedAtUtc = null)
    {
        if (Status != AttemptStatus.Submitted)
        {
            throw new InvalidOperationException(
                "STATE_INVALID: Only a Submitted attempt can transition to Graded.");
        }

        if (totalCount < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(totalCount), "Total question count must be at least 1.");
        }

        if (correctCount < 0 || correctCount > totalCount)
        {
            throw new ArgumentOutOfRangeException(nameof(correctCount), "Correct count must be between 0 and total count.");
        }

        if (scorePct < 0m || scorePct > 100m)
        {
            throw new ArgumentOutOfRangeException(nameof(scorePct), "Score percentage must be between 0 and 100.");
        }

        CorrectCount = correctCount;
        TotalCount = totalCount;
        ScorePct = scorePct;
        Status = AttemptStatus.Graded;
        GradedAtUtc = gradedAtUtc.HasValue
            ? NormalizeUtc(gradedAtUtc.Value)
            : DateTime.UtcNow;
    }

    private static DateTime NormalizeUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }
}
