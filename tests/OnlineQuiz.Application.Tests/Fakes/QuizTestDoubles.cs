using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Tests.Fakes;

internal sealed class FakeQuizRepository : IQuizRepository
{
    public List<Quiz> AddedQuizzes { get; } = new();

    public int NextId { get; set; } = 41;

    public Task<int> AddAsync(Quiz quiz, CancellationToken cancellationToken = default)
    {
        AddedQuizzes.Add(quiz);
        return Task.FromResult(NextId++);
    }
}

internal sealed class FakeCurrentUser : ICurrentUser
{
    public bool IsAuthenticated { get; set; }

    public int? UserId { get; set; }

    public string? Username { get; set; }

    public string? Role { get; set; }

    public static FakeCurrentUser Teacher(int userId = 1) => new()
    {
        IsAuthenticated = true,
        UserId = userId,
        Username = "teacher1",
        Role = "Teacher"
    };

    public static FakeCurrentUser Student(int userId = 2) => new()
    {
        IsAuthenticated = true,
        UserId = userId,
        Username = "student1",
        Role = "Student"
    };

    public static FakeCurrentUser Anonymous() => new();
}
