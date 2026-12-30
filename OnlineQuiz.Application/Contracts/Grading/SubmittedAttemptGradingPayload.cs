namespace OnlineQuiz.Application.Contracts.Grading;

public sealed record SubmittedAnswerSelection(int QuestionId, int ChoiceId);

public sealed record SubmittedAttemptGradingPayload(
    int AttemptId,
    int QuizId,
    int StudentId,
    int TotalQuizQuestionCount,
    DateTime SubmittedAtUtc,
    IReadOnlyList<SubmittedAnswerSelection> Answers);
