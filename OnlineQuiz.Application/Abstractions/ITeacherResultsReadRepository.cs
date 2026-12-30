using OnlineQuiz.Application.Contracts.Teacher;

namespace OnlineQuiz.Application.Abstractions;

public interface ITeacherResultsReadRepository
{
    Task<TeacherQuizResultsQueryResult> GetOwnedPublishedQuizResultsAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default);
}
