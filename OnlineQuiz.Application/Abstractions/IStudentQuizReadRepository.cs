using OnlineQuiz.Application.Contracts.Student;

namespace OnlineQuiz.Application.Abstractions;

public interface IStudentQuizReadRepository
{
    Task<IReadOnlyList<PublishedQuizSummaryDto>> ListPublishedQuizzesAsync(
        CancellationToken cancellationToken = default);

    Task<StudentQuizDetailDto?> GetPublishedQuizDetailAsync(
        int quizId,
        CancellationToken cancellationToken = default);
}
