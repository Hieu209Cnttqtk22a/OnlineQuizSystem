namespace OnlineQuiz.Application.Features.Quizzes.AddQuestion;

public enum AddQuestionFailureReason
{
    None = 0,
    ValidationFailed = 1,
    Forbidden = 2,
    QuizNotFound = 3,
    QuizNotDraft = 4
}
