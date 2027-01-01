using System.Reflection;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using Xunit;

namespace OnlineQuiz.Domain.Tests;

public sealed class QuizPublishTests
{
    private static void AttachQuestions(Quiz quiz, params Question[] questions)
    {
        var field = typeof(Quiz).GetField("_questions", BindingFlags.Instance | BindingFlags.NonPublic)
            ?? throw new InvalidOperationException("Quiz._questions field was not found.");
        var list = (List<Question>)field.GetValue(quiz)!;
        list.AddRange(questions);
    }

    private static Question CompleteQuestion(int questionNo, ChoiceLabel correctLabel = ChoiceLabel.A)
        => Question.CreateWithFourChoices(
            1,
            questionNo,
            $"Question {questionNo}",
            [
                Choice.Create(ChoiceLabel.A, "Alpha", correctLabel == ChoiceLabel.A),
                Choice.Create(ChoiceLabel.B, "Beta", correctLabel == ChoiceLabel.B),
                Choice.Create(ChoiceLabel.C, "Gamma", correctLabel == ChoiceLabel.C),
                Choice.Create(ChoiceLabel.D, "Delta", correctLabel == ChoiceLabel.D)
            ]);

    private static Question IncompleteQuestion(int questionNo)
    {
        var question = Question.Create(1, questionNo, $"Question {questionNo}");
        question.AddChoice(Choice.Create(ChoiceLabel.A, "Alpha", true));
        question.AddChoice(Choice.Create(ChoiceLabel.B, "Beta", false));
        question.AddChoice(Choice.Create(ChoiceLabel.C, "Gamma", false));
        return question;
    }

    private static Question QuestionWithoutCorrectChoice(int questionNo)
    {
        var question = Question.Create(1, questionNo, $"Question {questionNo}");
        question.AddChoice(Choice.Create(ChoiceLabel.A, "Alpha", false));
        question.AddChoice(Choice.Create(ChoiceLabel.B, "Beta", false));
        question.AddChoice(Choice.Create(ChoiceLabel.C, "Gamma", false));
        question.AddChoice(Choice.Create(ChoiceLabel.D, "Delta", false));
        return question;
    }

    [Fact]
    public void Publish_WithNoQuestions_ThrowsAndKeepsDraft()
    {
        var quiz = Quiz.CreateDraft(7, "Empty Draft");

        var exception = Assert.Throws<InvalidOperationException>(() => quiz.Publish());

        Assert.Contains("at least 1 question", exception.Message);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
        Assert.Null(quiz.PublishedAtUtc);
    }

    [Fact]
    public void Publish_WithCompleteQuestions_TransitionsToPublishedAndSetsUtcTimestamp()
    {
        var quiz = Quiz.CreateDraft(7, "Valid Quiz");
        AttachQuestions(quiz, CompleteQuestion(1, ChoiceLabel.C), CompleteQuestion(2, ChoiceLabel.B));

        quiz.Publish();

        Assert.Equal(QuizStatus.Published, quiz.Status);
        Assert.NotNull(quiz.PublishedAtUtc);
        Assert.Equal(DateTimeKind.Utc, quiz.PublishedAtUtc!.Value.Kind);
    }

    [Fact]
    public void Publish_WithExplicitUtcTimestamp_UsesProvidedTimestamp()
    {
        var quiz = Quiz.CreateDraft(7, "Valid Quiz");
        AttachQuestions(quiz, CompleteQuestion(1));
        var provided = new DateTime(2027, 1, 1, 12, 30, 0, DateTimeKind.Utc);

        quiz.Publish(provided);

        Assert.Equal(QuizStatus.Published, quiz.Status);
        Assert.Equal(provided, quiz.PublishedAtUtc);
    }

    [Fact]
    public void Publish_WithLocalTimestamp_NormalizesToUtc()
    {
        var quiz = Quiz.CreateDraft(7, "Valid Quiz");
        AttachQuestions(quiz, CompleteQuestion(1));
        var local = new DateTime(2027, 1, 1, 12, 30, 0, DateTimeKind.Local);

        quiz.Publish(local);

        Assert.Equal(QuizStatus.Published, quiz.Status);
        Assert.Equal(local.ToUniversalTime(), quiz.PublishedAtUtc);
        Assert.Equal(DateTimeKind.Utc, quiz.PublishedAtUtc!.Value.Kind);
    }

    [Fact]
    public void Publish_WithIncompleteQuestion_ThrowsAndKeepsDraft()
    {
        var quiz = Quiz.CreateDraft(7, "Incomplete Quiz");
        AttachQuestions(quiz, IncompleteQuestion(1));

        var exception = Assert.Throws<InvalidOperationException>(() => quiz.Publish());

        Assert.Contains("Question 1 must have exactly 4 choices (A-D)", exception.Message);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
        Assert.Null(quiz.PublishedAtUtc);
    }

    [Fact]
    public void Publish_WithQuestionMissingCorrectChoice_ThrowsAndKeepsDraft()
    {
        var quiz = Quiz.CreateDraft(7, "No Key Quiz");
        AttachQuestions(quiz, QuestionWithoutCorrectChoice(1));

        var exception = Assert.Throws<InvalidOperationException>(() => quiz.Publish());

        Assert.Contains("Question 1 must have exactly 1 correct choice", exception.Message);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
        Assert.Null(quiz.PublishedAtUtc);
    }

    [Fact]
    public void Publish_WithOneIncompleteQuestionAmongValidQuestions_ThrowsAndKeepsDraft()
    {
        var quiz = Quiz.CreateDraft(7, "Partially Complete Quiz");
        AttachQuestions(quiz, CompleteQuestion(1), IncompleteQuestion(2));

        var exception = Assert.Throws<InvalidOperationException>(() => quiz.Publish());

        Assert.Contains("Question 2 must have exactly 4 choices (A-D)", exception.Message);
        Assert.Equal(QuizStatus.Draft, quiz.Status);
        Assert.Null(quiz.PublishedAtUtc);
    }

    [Fact]
    public void Publish_WhenAlreadyPublished_ThrowsAndPreservesOriginalTimestamp()
    {
        var quiz = Quiz.CreateDraft(7, "Valid Quiz");
        AttachQuestions(quiz, CompleteQuestion(1));
        var firstPublishedAt = new DateTime(2027, 1, 1, 10, 0, 0, DateTimeKind.Utc);
        quiz.Publish(firstPublishedAt);

        var exception = Assert.Throws<InvalidOperationException>(
            () => quiz.Publish(new DateTime(2027, 1, 2, 10, 0, 0, DateTimeKind.Utc)));

        Assert.Contains("already Published", exception.Message);
        Assert.Equal(QuizStatus.Published, quiz.Status);
        Assert.Equal(firstPublishedAt, quiz.PublishedAtUtc);
    }
}
