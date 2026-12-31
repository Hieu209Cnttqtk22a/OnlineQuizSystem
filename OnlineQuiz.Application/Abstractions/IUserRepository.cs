using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default);

    Task<User?> FindByIdAsync(int userId, CancellationToken cancellationToken = default);
}
