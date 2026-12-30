using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Domain.Entities;

public sealed class Choice
{
    private Choice()
    {
    }

    private Choice(int questionId, ChoiceLabel label, string choiceText, bool isCorrect)
    {
        QuestionId = questionId;
        Label = label;
        ChoiceText = choiceText;
        IsCorrect = isCorrect;
    }

    public int ChoiceId { get; private set; }

    public int QuestionId { get; private set; }

    public ChoiceLabel Label { get; private set; }

    public string ChoiceText { get; private set; } = string.Empty;

    public bool IsCorrect { get; private set; }

    public Question? Question { get; private set; }

    public static Choice Create(ChoiceLabel label, string choiceText, bool isCorrect)
    {
        if (!Enum.IsDefined(label))
        {
            throw new ArgumentOutOfRangeException(nameof(label), "Choice label must be A, B, C, or D.");
        }

        var trimmedText = choiceText?.Trim() ?? string.Empty;
        if (trimmedText.Length < 1)
        {
            throw new ArgumentException("Choice text must contain at least 1 character after trimming.", nameof(choiceText));
        }

        return new Choice(0, label, trimmedText, isCorrect);
    }

    public static Choice CreateForQuestion(int questionId, ChoiceLabel label, string choiceText, bool isCorrect)
    {
        if (questionId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(questionId), "Question ID must be positive.");
        }

        var choice = Create(label, choiceText, isCorrect);
        choice.QuestionId = questionId;
        return choice;
    }
}
