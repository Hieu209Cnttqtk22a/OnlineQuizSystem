using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using Xunit;

namespace OnlineQuiz.Domain.Tests;

public sealed class QuizPublishTests
{
    private static Question BuildCompleteQuestion(int quizId, int questionNo, ChoiceLabel correctLabel = ChoiceLabel.B)
        => Question.CreateWithFourChoices(
            quizId,
            questionNo,
            $"Question {questionNo}",
            [
                Choice.Create(ChoiceLabel.A, "Option A", correctLabel == ChoiceLabel.A),
                Choice.Create(ChoiceLabel.B, "Option B", correctLabel == ChoiceLabel.B),
                Choice.Create(ChoiceLabel.C, "Option C", correctLabel == ChoiceLabel.C),
                Choice.Create(ChoiceLabel.D, "Option D", correctLabel == ChoiceLabel.D)
            ]);

    [Fact]
    public void Publish_WithOneCompleteQuestion_TransitionsToPublishedAndSetsUtcTimestamp()
    {
        var quiz = Quiz.CreateDraft(1, "Single Question Quiz");
        quiz.AddQuestion(BuildCompleteQuestion(quizId: 1, questionNo: 1));
        var publishTime = new DateTime(2026, 12, 30, 12, 0, 0, DateTimeKind.Unspecified);

        quiz.Publish(publishTime);

        Assert.Equal(QuizStatus.Published, quiz.Status);
        Assert.Equal(new DateTime(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc), quiz.PublishedAtUtc);
        Assert.Equal(DateTimeKind.Utc, quiz.PublishedAtUtc!.Value.Kind);
    }

    [Fact]
    public void Publish_WithZeroQuestions_ThrowsPublishInvalidAndRemainsDraft()
    {
        var quiz = Quiz.CreateDraft(1, "Empty Quiz");

        var ex = Assert.Throws<InvalidOperationException>(() => quiz.Publish());

        Assert.Contains("PUBLISH_INVALID", ex.Message, StringComparison.Ordinal);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
        Assert.Null(quiz.PublishedAtUtc);
    }

    [Fact]
    public void Publish_WithFewerThanFourChoices_ThrowsPublishInvalidAndRemainsDraft()
    {
        var quiz = Quiz.CreateDraft(1, "Q");
        var incompleteQuestion = Question.Create(1, 1, "Incomplete question");
        incompleteQuestion.AddChoice(Choice.Create(ChoiceLabel.A, "Alpha", false));
        incompleteQuestion.AddChoice(Choice.Create(ChoiceLabel.B, "Beta", true));
        incompleteQuestion.AddChoice(Choice.Create(ChoiceLabel.C, "Gamma", false));
        quiz.AddQuestion(incompleteQuestion);

        var ex = Assert.Throws<InvalidOperationException>(() => quiz.Publish());

        Assert.Contains("PUBLISH_INVALID", ex.Message, StringComparison.Ordinal);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
        Assert.Null(quiz.PublishedAtUtc);
    }

    [Fact]
    public void Publish_WithFourChoicesButZeroCorrectKey_ThrowsPublishInvalidAndRemainsDraft()
    {
        var quiz = Quiz.CreateDraft(1, "No Key Quiz");
        var noKeyQuestion = Question.Create(1, 1, "No correct answer");
        noKeyQuestion.AddChoice(Choice.Create(ChoiceLabel.A, "Alpha", false));
        noKeyQuestion.AddChoice(Choice.Create(ChoiceLabel.B, "Beta", false));
        noKeyQuestion.AddChoice(Choice.Create(ChoiceLabel.C, "Gamma", false));
        noKeyQuestion.AddChoice(Choice.Create(ChoiceLabel.D, "Delta", false));
        quiz.AddQuestion(noKeyQuestion);

        var ex = Assert.Throws<InvalidOperationException>(() => quiz.Publish());

        Assert.Contains("PUBLISH_INVALID", ex.Message, StringComparison.Ordinal);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
    }

    [Fact]
    public void Publish_WhenAlreadyPublished_ThrowsLockViolation()
    {
        var quiz = Quiz.CreateDraft(1, "Already Published Quiz");
        quiz.AddQuestion(BuildCompleteQuestion(1, 1));
        quiz.Publish();

        var ex = Assert.Throws<InvalidOperationException>(() => quiz.Publish());

        Assert.Contains("LOCK_VIOLATION", ex.Message, StringComparison.Ordinal);
        Assert.Throws<InvalidOperationException>(() => quiz.AddQuestion(BuildCompleteQuestion(1, 2)));
    }
}
