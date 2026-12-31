using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Tests.Fakes;

internal sealed class FakeQuizRepository : IQuizRepository
{
    private readonly List<Quiz> _quizzes = new();

    public IReadOnlyList<Quiz> AddedQuizzes => _quizzes;

    public int AddCount => _quizzes.Count;

    public Task<Quiz> AddAsync(Quiz quiz, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(quiz);
        _quizzes.Add(quiz);
        return Task.FromResult(quiz);
    }

    public Task<Quiz?> GetByIdAsync(int quizId, CancellationToken cancellationToken = default)
    {
        var match = _quizzes.SingleOrDefault(q => q.QuizId == quizId);
        return Task.FromResult(match);
    }

    public Task<IReadOnlyList<Quiz>> GetByTeacherIdAsync(int teacherId, CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Quiz> matches = _quizzes
            .Where(q => q.TeacherId == teacherId)
            .OrderByDescending(q => q.CreatedAtUtc)
            .ThenByDescending(q => q.QuizId)
            .ToArray();
        return Task.FromResult(matches);
    }
}
