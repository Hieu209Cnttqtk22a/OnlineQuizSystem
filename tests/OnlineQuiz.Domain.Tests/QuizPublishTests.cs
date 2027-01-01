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

    private static Question BuildIncompleteQuestion(int quizId, int questionNo)
    {
        var question = Question.Create(quizId, questionNo, $"Question {questionNo}");
        question.AddChoice(Choice.Create(ChoiceLabel.A, "Alpha", true));
        question.AddChoice(Choice.Create(ChoiceLabel.B, "Beta", false));
        question.AddChoice(Choice.Create(ChoiceLabel.C, "Gamma", false));
        return question;
    }

    private static Question BuildQuestionWithoutCorrectChoice(int quizId, int questionNo)
    {
        var question = Question.Create(quizId, questionNo, $"Question {questionNo}");
        question.AddChoice(Choice.Create(ChoiceLabel.A, "Alpha", false));
        question.AddChoice(Choice.Create(ChoiceLabel.B, "Beta", false));
        question.AddChoice(Choice.Create(ChoiceLabel.C, "Gamma", false));
        question.AddChoice(Choice.Create(ChoiceLabel.D, "Delta", false));
        return question;
    }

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
    public void Publish_WithMultipleCompleteQuestions_TransitionsToPublished()
    {
        var quiz = Quiz.CreateDraft(1, "Two Question Quiz");
        quiz.AddQuestion(BuildCompleteQuestion(1, 1, ChoiceLabel.C));
        quiz.AddQuestion(BuildCompleteQuestion(1, 2, ChoiceLabel.A));

        quiz.Publish();

        Assert.Equal(QuizStatus.Published, quiz.Status);
        Assert.NotNull(quiz.PublishedAtUtc);
        Assert.Equal(DateTimeKind.Utc, quiz.PublishedAtUtc!.Value.Kind);
    }

    [Fact]
    public void Publish_WithLocalTimestamp_NormalizesToUtc()
    {
        var quiz = Quiz.CreateDraft(1, "Local Timestamp Quiz");
        quiz.AddQuestion(BuildCompleteQuestion(1, 1));
        var local = new DateTime(2027, 1, 1, 12, 30, 0, DateTimeKind.Local);

        quiz.Publish(local);

        Assert.Equal(QuizStatus.Published, quiz.Status);
        Assert.Equal(local.ToUniversalTime(), quiz.PublishedAtUtc);
        Assert.Equal(DateTimeKind.Utc, quiz.PublishedAtUtc!.Value.Kind);
    }

    [Fact]
    public void Publish_WithExplicitUtcTimestamp_UsesProvidedTimestamp()
    {
        var quiz = Quiz.CreateDraft(1, "Explicit Utc Quiz");
        quiz.AddQuestion(BuildCompleteQuestion(1, 1));
        var provided = new DateTime(2027, 1, 1, 12, 30, 0, DateTimeKind.Utc);

        quiz.Publish(provided);

        Assert.Equal(QuizStatus.Published, quiz.Status);
        Assert.Equal(provided, quiz.PublishedAtUtc);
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
    public void Publish_WithOneIncompleteQuestionAmongValidQuestions_ThrowsPublishInvalidAndRemainsDraft()
    {
        var quiz = Quiz.CreateDraft(1, "Partially Complete Quiz");
        quiz.AddQuestion(BuildCompleteQuestion(1, 1));
        quiz.AddQuestion(BuildIncompleteQuestion(1, 2));

        var ex = Assert.Throws<InvalidOperationException>(() => quiz.Publish());

        Assert.Contains("PUBLISH_INVALID", ex.Message, StringComparison.Ordinal);
        Assert.Contains("Question 2", ex.Message, StringComparison.Ordinal);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
        Assert.Null(quiz.PublishedAtUtc);
    }

    [Fact]
    public void Publish_WithFourChoicesButZeroCorrectKey_ThrowsPublishInvalidAndRemainsDraft()
    {
        var quiz = Quiz.CreateDraft(1, "No Key Quiz");
        quiz.AddQuestion(BuildQuestionWithoutCorrectChoice(1, 1));

        var ex = Assert.Throws<InvalidOperationException>(() => quiz.Publish());

        Assert.Contains("PUBLISH_INVALID", ex.Message, StringComparison.Ordinal);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
        Assert.Null(quiz.PublishedAtUtc);
    }

    [Fact]
    public void Publish_WhenAlreadyPublished_ThrowsLockViolationAndPreservesOriginalTimestamp()
    {
        var quiz = Quiz.CreateDraft(1, "Already Published Quiz");
        quiz.AddQuestion(BuildCompleteQuestion(1, 1));
        var firstPublishedAt = new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        quiz.Publish(firstPublishedAt);

        var ex = Assert.Throws<InvalidOperationException>(
            () => quiz.Publish(new DateTime(2027, 1, 2, 10, 0, 0, DateTimeKind.Utc)));

        Assert.Contains("LOCK_VIOLATION", ex.Message, StringComparison.Ordinal);
        Assert.Equal(QuizStatus.Published, quiz.Status);
        Assert.Equal(firstPublishedAt, quiz.PublishedAtUtc);
        Assert.Throws<InvalidOperationException>(() => quiz.AddQuestion(BuildCompleteQuestion(1, 2)));
    }
}
