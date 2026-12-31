using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Abstractions;

public interface IQuizRepository
{
    Task<Quiz> AddAsync(Quiz quiz, CancellationToken cancellationToken = default);

    Task<Quiz?> GetByIdAsync(int quizId, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Quiz>> GetByTeacherIdAsync(int teacherId, CancellationToken cancellationToken = default);
}
