namespace OnlineQuiz.Domain.Entities;

public sealed class Answer
{
    private Answer()
    {
    }

    private Answer(int attemptId, int questionId, int choiceId)
    {
        AttemptId = attemptId;
        QuestionId = questionId;
        ChoiceId = choiceId;
    }

    public int AnswerId { get; private set; }

    public int AttemptId { get; private set; }

    public int QuestionId { get; private set; }

    public int ChoiceId { get; private set; }

    public Attempt? Attempt { get; private set; }

    public Question? Question { get; private set; }

    public Choice? Choice { get; private set; }

    public static Answer Create(int attemptId, int questionId, int choiceId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attemptId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(questionId);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(choiceId);

        return new Answer(attemptId, questionId, choiceId);
    }
}
