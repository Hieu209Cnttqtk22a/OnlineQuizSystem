namespace OnlineQuiz.Application.Abstractions;

public interface IQuizOwnershipGuard
{
    Task<bool> IsOwnedByTeacherAsync(int quizId, int teacherId, CancellationToken cancellationToken = default);
}
