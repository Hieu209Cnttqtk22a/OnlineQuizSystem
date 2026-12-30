using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using Xunit;

namespace OnlineQuiz.Domain.Tests;

public sealed class QuestionAndChoiceTests
{
    private static Choice[] CreateValidFourChoices(ChoiceLabel correctLabel = ChoiceLabel.B)
        =>
        [
            Choice.Create(ChoiceLabel.A, "Option A", correctLabel == ChoiceLabel.A),
            Choice.Create(ChoiceLabel.B, "Option B", correctLabel == ChoiceLabel.B),
            Choice.Create(ChoiceLabel.C, "Option C", correctLabel == ChoiceLabel.C),
            Choice.Create(ChoiceLabel.D, "Option D", correctLabel == ChoiceLabel.D)
        ];

    [Fact]
    public void Choice_Create_TrimsTextAndSetsProperties()
    {
        var choice = Choice.Create(ChoiceLabel.C, "  Mitochondrion  ", true);

        Assert.Equal(ChoiceLabel.C, choice.Label);
        Assert.Equal("Mitochondrion", choice.ChoiceText);
        Assert.True(choice.IsCorrect);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public void Choice_Create_RejectsBlankText(string? choiceText)
    {
        Assert.Throws<ArgumentException>(() => Choice.Create(ChoiceLabel.A, choiceText!, false));
    }

    [Fact]
    public void Choice_Create_RejectsUndefinedLabel()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Choice.Create((ChoiceLabel)99, "Valid", false));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    public void Choice_CreateForQuestion_RejectsNonPositiveQuestionId(int questionId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Choice.CreateForQuestion(questionId, ChoiceLabel.A, "Valid", false));
    }

    [Fact]
    public void Question_Create_TrimsStemAndSetsFields()
    {
        var question = Question.Create(quizId: 10, questionNo: 1, stem: "  What is 2 + 2?  ");

        Assert.Equal(10, question.QuizId);
        Assert.Equal(1, question.QuestionNo);
        Assert.Equal("What is 2 + 2?", question.Stem);
        Assert.Empty(question.Choices);
    }

    [Theory]
    [InlineData(0, 1, "Stem")]
    [InlineData(-1, 1, "Stem")]
    [InlineData(1, 0, "Stem")]
    [InlineData(1, -2, "Stem")]
    public void Question_Create_RejectsNonPositiveIdsOrNumbers(int quizId, int questionNo, string stem)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => Question.Create(quizId, questionNo, stem));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Question_Create_RejectsBlankStem(string? stem)
    {
        Assert.Throws<ArgumentException>(() => Question.Create(1, 1, stem!));
    }

    [Fact]
    public void Question_CreateWithFourChoices_OrdersLabelsAndEnforcesSingleKey()
    {
        var unsortedChoices = new[]
        {
            Choice.Create(ChoiceLabel.D, "9", false),
            Choice.Create(ChoiceLabel.B, "4", true),
            Choice.Create(ChoiceLabel.A, "3", false),
            Choice.Create(ChoiceLabel.C, "6", false)
        };

        var question = Question.CreateWithFourChoices(1, 1, "Solve 2x + 5 = 13", unsortedChoices);

        Assert.Equal(4, question.Choices.Count);
        Assert.Equal(
            new[] { ChoiceLabel.A, ChoiceLabel.B, ChoiceLabel.C, ChoiceLabel.D },
            question.Choices.Select(c => c.Label));
        var correct = Assert.Single(question.Choices, c => c.IsCorrect);
        Assert.Equal(ChoiceLabel.B, correct.Label);
    }

    [Fact]
    public void Question_CreateWithFourChoices_RejectsWrongChoiceCount()
    {
        var threeChoices = CreateValidFourChoices().Take(3).ToArray();
        Assert.Throws<ArgumentException>(() => Question.CreateWithFourChoices(1, 1, "Stem", threeChoices));
    }

    [Fact]
    public void Question_CreateWithFourChoices_RejectsDuplicateLabels()
    {
        var duplicateLabelChoices = new[]
        {
            Choice.Create(ChoiceLabel.A, "One", true),
            Choice.Create(ChoiceLabel.A, "Two", false),
            Choice.Create(ChoiceLabel.C, "Three", false),
            Choice.Create(ChoiceLabel.D, "Four", false)
        };

        Assert.Throws<ArgumentException>(() => Question.CreateWithFourChoices(1, 1, "Stem", duplicateLabelChoices));
    }

    [Fact]
    public void Question_CreateWithFourChoices_RejectsZeroOrMultipleCorrectChoices()
    {
        var zeroCorrect = new[]
        {
            Choice.Create(ChoiceLabel.A, "One", false),
            Choice.Create(ChoiceLabel.B, "Two", false),
            Choice.Create(ChoiceLabel.C, "Three", false),
            Choice.Create(ChoiceLabel.D, "Four", false)
        };
        Assert.Throws<ArgumentException>(() => Question.CreateWithFourChoices(1, 1, "Stem", zeroCorrect));

        var twoCorrect = new[]
        {
            Choice.Create(ChoiceLabel.A, "One", true),
            Choice.Create(ChoiceLabel.B, "Two", true),
            Choice.Create(ChoiceLabel.C, "Three", false),
            Choice.Create(ChoiceLabel.D, "Four", false)
        };
        Assert.Throws<ArgumentException>(() => Question.CreateWithFourChoices(1, 1, "Stem", twoCorrect));
    }

    [Fact]
    public void Question_AddChoice_RejectsDuplicateLabelAndSecondCorrectKey()
    {
        var question = Question.Create(1, 1, "Partial Draft Stem");
        question.AddChoice(Choice.Create(ChoiceLabel.A, "Alpha", true));

        Assert.Throws<InvalidOperationException>(() => question.AddChoice(Choice.Create(ChoiceLabel.A, "Duplicate A", false)));
        Assert.Throws<InvalidOperationException>(() => question.AddChoice(Choice.Create(ChoiceLabel.B, "Second Key", true)));
    }
}
