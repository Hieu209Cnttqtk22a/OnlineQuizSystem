using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Abstractions;

public interface IQuizRepository
{
    Task<int> AddAsync(Quiz quiz, CancellationToken cancellationToken = default);
}
