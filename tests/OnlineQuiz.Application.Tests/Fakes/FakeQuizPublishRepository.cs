using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Tests.Fakes;

internal sealed class FakeQuizPublishRepository : IQuizPublishRepository
{
    public Dictionary<int, Quiz> QuizzesById { get; } = new();

    public bool MarkPublishedResult { get; set; } = true;

    public int GetCount { get; private set; }

    public int MarkPublishedCount { get; private set; }

    public int? LastTeacherId { get; private set; }

    public int? LastQuizId { get; private set; }

    public DateTime? LastPublishedAtUtc { get; private set; }

    public Task<Quiz?> GetQuizWithQuestionsAsync(
        int quizId,
        CancellationToken cancellationToken = default)
    {
        GetCount++;
        QuizzesById.TryGetValue(quizId, out var quiz);
        return Task.FromResult(quiz);
    }

    public Task<bool> MarkPublishedAsync(
        int teacherId,
        int quizId,
        DateTime publishedAtUtc,
        CancellationToken cancellationToken = default)
    {
        MarkPublishedCount++;
        LastTeacherId = teacherId;
        LastQuizId = quizId;
        LastPublishedAtUtc = publishedAtUtc;
        return Task.FromResult(MarkPublishedResult);
    }
}
