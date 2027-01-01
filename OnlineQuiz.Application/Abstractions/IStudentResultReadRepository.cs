using OnlineQuiz.Application.Contracts.Student;

namespace OnlineQuiz.Application.Abstractions;

public interface IStudentResultReadRepository
{
    Task<StudentAttemptResultDto?> GetOwnedGradedAttemptResultAsync(
        int studentId,
        int attemptId,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<StudentAttemptHistoryItemDto>> ListOwnedGradedHistoryAsync(
        int studentId,
        CancellationToken cancellationToken = default);
}
