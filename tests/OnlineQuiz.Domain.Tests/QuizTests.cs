using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using Xunit;

namespace OnlineQuiz.Domain.Tests;

public sealed class QuizTests
{
    [Fact]
    public void CreateDraft_WithValidTitle_TrimsTitleSetsDraftAndNormalizesUtc()
    {
        var createdAt = new DateTime(2026, 12, 30, 8, 30, 0, DateTimeKind.Unspecified);

        var quiz = Quiz.CreateDraft(teacherId: 1, title: "  Week 1 Math Quiz  ", createdAtUtc: createdAt);

        Assert.Equal(1, quiz.TeacherId);
        Assert.Equal("Week 1 Math Quiz", quiz.Title);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
        Assert.Equal(DateTimeKind.Utc, quiz.CreatedAtUtc.Kind);
        Assert.Equal(new DateTime(2026, 12, 30, 8, 30, 0, DateTimeKind.Utc), quiz.CreatedAtUtc);
        Assert.Null(quiz.PublishedAtUtc);
    }

    [Theory]
    [InlineData("Q")]
    [InlineData("  Q  ")]
    public void CreateDraft_WithSingleCharacterTitle_Succeeds(string title)
    {
        var quiz = Quiz.CreateDraft(teacherId: 1, title: title);

        Assert.Equal("Q", quiz.Title);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
        Assert.Equal(DateTimeKind.Utc, quiz.CreatedAtUtc.Kind);
        Assert.Null(quiz.PublishedAtUtc);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void CreateDraft_RejectsBlankOrWhitespaceTitle(string? title)
    {
        Assert.Throws<ArgumentException>(() => Quiz.CreateDraft(teacherId: 1, title: title!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-999)]
    public void CreateDraft_RejectsNonPositiveTeacherId(int teacherId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Quiz.CreateDraft(teacherId: teacherId, title: "Valid Title"));
    }

    [Fact]
    public void CreateDraft_WithLocalTimestamp_ConvertsToUtc()
    {
        var localTime = new DateTime(2026, 12, 30, 10, 0, 0, DateTimeKind.Local);

        var quiz = Quiz.CreateDraft(teacherId: 2, title: "Algebra Quiz", createdAtUtc: localTime);

        Assert.Equal(DateTimeKind.Utc, quiz.CreatedAtUtc.Kind);
        Assert.Equal(localTime.ToUniversalTime(), quiz.CreatedAtUtc);
    }
}
