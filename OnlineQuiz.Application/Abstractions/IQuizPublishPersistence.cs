namespace OnlineQuiz.Application.Abstractions;

public interface IQuizPublishPersistence
{
    Task<QuizPublishPersistenceResult> PublishOwnedDraftAsync(
        int teacherId,
        int quizId,
        DateTime? publishedAtUtc = null,
        CancellationToken cancellationToken = default);
}
