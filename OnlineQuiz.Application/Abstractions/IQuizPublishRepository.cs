using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Abstractions;

public interface IQuizPublishRepository
{
    Task<Quiz?> GetQuizWithQuestionsAsync(
        int quizId,
        CancellationToken cancellationToken = default);

    Task<bool> MarkPublishedAsync(
        int teacherId,
        int quizId,
        DateTime publishedAtUtc,
        CancellationToken cancellationToken = default);
}
