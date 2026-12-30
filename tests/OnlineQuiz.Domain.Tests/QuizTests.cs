using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using Xunit;

namespace OnlineQuiz.Domain.Tests;

public sealed class QuizTests
{
    [Fact]
    public void CreateDraft_TrimsTitleAndDefaultsToDraft()
    {
        var before = DateTime.UtcNow.AddSeconds(-1);

        var quiz = Quiz.CreateDraft(7, "  Week 1 Math Quiz  ");

        Assert.Equal(7, quiz.TeacherId);
        Assert.Equal("Week 1 Math Quiz", quiz.Title);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
        Assert.Null(quiz.PublishedAtUtc);
        Assert.InRange(quiz.CreatedAtUtc, before, DateTime.UtcNow.AddSeconds(1));
    }

    [Fact]
    public void CreateDraft_AcceptsSingleCharacterTitle()
    {
        var quiz = Quiz.CreateDraft(7, "Q");

        Assert.Equal("Q", quiz.Title);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void CreateDraft_RejectsBlankOrWhitespaceTitle(string? title)
    {
        Assert.Throws<ArgumentException>(() => Quiz.CreateDraft(7, title!));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void CreateDraft_RejectsNonPositiveTeacherId(int teacherId)
    {
        Assert.Throws<ArgumentException>(() => Quiz.CreateDraft(teacherId, "Valid Title"));
    }

    [Fact]
    public void CreateDraft_RejectsTitleLongerThanMaximum()
    {
        var tooLong = new string('a', 121);

        Assert.Throws<ArgumentException>(() => Quiz.CreateDraft(7, tooLong));
    }

    [Fact]
    public void CreateDraft_TrimsTitleBeforeLengthValidation()
    {
        var padded = "  " + new string('a', 120) + "  ";

        var quiz = Quiz.CreateDraft(7, padded);

        Assert.Equal(120, quiz.Title.Length);
    }
}
