namespace OnlineQuiz.Application.Features.Quizzes.Publish;

public enum PublishQuizFailureReason
{
    None = 0,
    InvalidQuiz = 1,
    Forbidden = 2,
    QuizNotFound = 3,
    AlreadyPublished = 4
}
