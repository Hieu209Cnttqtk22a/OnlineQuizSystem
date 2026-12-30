using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Domain.Entities;

public sealed class Question
{
    private static readonly ChoiceLabel[] RequiredLabels =
    [
        ChoiceLabel.A,
        ChoiceLabel.B,
        ChoiceLabel.C,
        ChoiceLabel.D
    ];

    private readonly List<Choice> _choices = [];

    private Question()
    {
    }

    private Question(int quizId, int questionNo, string stem)
    {
        QuizId = quizId;
        QuestionNo = questionNo;
        Stem = stem;
    }

    public int QuestionId { get; private set; }

    public int QuizId { get; private set; }

    public int QuestionNo { get; private set; }

    public string Stem { get; private set; } = string.Empty;

    public Quiz? Quiz { get; private set; }

    public IReadOnlyCollection<Choice> Choices => _choices;

    public static Question Create(int quizId, int questionNo, string stem)
    {
        if (quizId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(quizId), "Quiz ID must be positive.");
        }

        if (questionNo < 1)
        {
            throw new ArgumentOutOfRangeException(nameof(questionNo), "Question number must be at least 1.");
        }

        var trimmedStem = stem?.Trim() ?? string.Empty;
        if (trimmedStem.Length < 1)
        {
            throw new ArgumentException("Question stem must contain at least 1 character after trimming.", nameof(stem));
        }

        return new Question(quizId, questionNo, trimmedStem);
    }

    public static Question CreateWithFourChoices(
        int quizId,
        int questionNo,
        string stem,
        IReadOnlyCollection<Choice> choices)
    {
        ArgumentNullException.ThrowIfNull(choices);

        if (choices.Count != RequiredLabels.Length)
        {
            throw new ArgumentException("A complete MCQ question must have exactly 4 choices (A-D).", nameof(choices));
        }

        var orderedChoices = choices.OrderBy(choice => choice.Label).ToList();
        var labels = orderedChoices.Select(choice => choice.Label).ToArray();
        if (!labels.SequenceEqual(RequiredLabels))
        {
            throw new ArgumentException("Choices must cover labels A, B, C, and D exactly once.", nameof(choices));
        }

        var correctCount = orderedChoices.Count(choice => choice.IsCorrect);
        if (correctCount != 1)
        {
            throw new ArgumentException("A complete MCQ question must have exactly 1 correct choice.", nameof(choices));
        }

        var question = Create(quizId, questionNo, stem);
        foreach (var choice in orderedChoices)
        {
            question.AddChoice(choice);
        }

        return question;
    }

    public void AddChoice(Choice choice)
    {
        ArgumentNullException.ThrowIfNull(choice);

        if (_choices.Any(existing => existing.Label == choice.Label))
        {
            throw new InvalidOperationException($"Choice label '{choice.Label}' already exists on this question.");
        }

        if (choice.IsCorrect && _choices.Any(existing => existing.IsCorrect))
        {
            throw new InvalidOperationException("Question already has a correct choice.");
        }

        _choices.Add(choice);
    }
}
