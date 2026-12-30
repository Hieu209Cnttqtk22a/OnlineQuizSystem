using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> FindByUsernameAsync(string username, CancellationToken cancellationToken = default);
}
