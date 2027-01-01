using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Tests.Fakes;

internal sealed class FakeQuestionChoiceRepository : IQuestionChoiceRepository
{
    private readonly List<Question> _questions = new();

    public IReadOnlyList<Question> AddedQuestions => _questions;

    public int AddCount => _questions.Count;

    public int GetNextQuestionNoCount { get; private set; }

    public Task<Question> AddQuestionWithChoicesAsync(
        int teacherId,
        Question question,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(question);
        _questions.Add(question);
        return Task.FromResult(question);
    }

    public Task<IReadOnlyList<Question>> GetOwnedQuizQuestionsAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        IReadOnlyList<Question> matches = _questions
            .Where(question => question.QuizId == quizId)
            .OrderBy(question => question.QuestionNo)
            .ToArray();
        return Task.FromResult(matches);
    }

    public Task<int> GetNextQuestionNoAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        GetNextQuestionNoCount++;
        var next = _questions
            .Where(question => question.QuizId == quizId)
            .Select(question => question.QuestionNo)
            .DefaultIfEmpty(0)
            .Max() + 1;
        return Task.FromResult(next);
    }
}
