using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using Xunit;

namespace OnlineQuiz.Domain.Tests;

public sealed class AttemptAndAnswerTests
{
    [Fact]
    public void Attempt_Start_InitializesInProgressWithNormalizedUtcTimestamp()
    {
        var started = new DateTime(2026, 12, 30, 10, 0, 0, DateTimeKind.Unspecified);

        var attempt = Attempt.Start(quizId: 1, studentId: 2, startedAtUtc: started);

        Assert.Equal(1, attempt.QuizId);
        Assert.Equal(2, attempt.StudentId);
        Assert.Equal(AttemptStatus.InProgress, attempt.Status);
        Assert.Equal(DateTimeKind.Utc, attempt.StartedAtUtc.Kind);
        Assert.Null(attempt.SubmittedAtUtc);
        Assert.Null(attempt.GradedAtUtc);
        Assert.Null(attempt.CorrectCount);
        Assert.Null(attempt.TotalCount);
        Assert.Null(attempt.ScorePct);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(-1, 1)]
    [InlineData(1, 0)]
    [InlineData(1, -5)]
    public void Attempt_Start_RejectsNonPositiveIds(int quizId, int studentId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Attempt.Start(quizId, studentId));
    }

    [Fact]
    public void Attempt_Lifecycle_EnforcesOneWayInProgressToSubmittedToGraded()
    {
        var attempt = Attempt.Start(1, 2);

        // Cannot skip InProgress -> Graded
        var skipEx = Assert.Throws<InvalidOperationException>(() => attempt.MarkGraded(4, 5, 80.0m));
        Assert.Contains("STATE_INVALID", skipEx.Message, StringComparison.Ordinal);
        Assert.Equal(AttemptStatus.InProgress, attempt.Status);

        attempt.MarkSubmitted(new DateTime(2026, 12, 30, 10, 5, 0, DateTimeKind.Utc));
        Assert.Equal(AttemptStatus.Submitted, attempt.Status);
        Assert.NotNull(attempt.SubmittedAtUtc);

        // Cannot double-submit
        Assert.Throws<InvalidOperationException>(() => attempt.MarkSubmitted());

        attempt.MarkGraded(4, 5, 80.0m, new DateTime(2026, 12, 30, 10, 5, 1, DateTimeKind.Utc));
        Assert.Equal(AttemptStatus.Graded, attempt.Status);
        Assert.Equal(4, attempt.CorrectCount);
        Assert.Equal(5, attempt.TotalCount);
        Assert.Equal(80.0m, attempt.ScorePct);
        Assert.NotNull(attempt.GradedAtUtc);

        // Cannot re-submit or re-grade Graded attempt
        Assert.Throws<InvalidOperationException>(() => attempt.MarkSubmitted());
        Assert.Throws<InvalidOperationException>(() => attempt.MarkGraded(5, 5, 100.0m));
    }

    [Theory]
    [InlineData(-1, 5, 0)]
    [InlineData(6, 5, 100)]
    [InlineData(0, 0, 0)]
    [InlineData(4, 5, -0.01)]
    [InlineData(4, 5, 100.01)]
    public void Attempt_MarkGraded_RejectsInvalidScoreCountsOrPercentages(int correct, int total, decimal scorePct)
    {
        var attempt = Attempt.Start(1, 2);
        attempt.MarkSubmitted();

        Assert.Throws<ArgumentOutOfRangeException>(() => attempt.MarkGraded(correct, total, scorePct));
        Assert.Equal(AttemptStatus.Submitted, attempt.Status);
    }

    [Theory]
    [InlineData(0, 1, 1)]
    [InlineData(1, 0, 1)]
    [InlineData(1, 1, 0)]
    [InlineData(-1, 1, 1)]
    public void Answer_Create_RejectsNonPositiveIds(int attemptId, int questionId, int choiceId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Answer.Create(attemptId, questionId, choiceId));
    }

    [Fact]
    public void Answer_Create_WithValidIds_SetsProperties()
    {
        var answer = Answer.Create(10, 20, 30);

        Assert.Equal(10, answer.AttemptId);
        Assert.Equal(20, answer.QuestionId);
        Assert.Equal(30, answer.ChoiceId);
    }
}
