using OnlineQuiz.Domain.Entities;

namespace OnlineQuiz.Application.Abstractions;

public interface IQuestionChoiceRepository
{
    Task<Question> AddQuestionWithChoicesAsync(
        int teacherId,
        Question question,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Question>> GetOwnedQuizQuestionsAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default);

    Task<int> GetNextQuestionNoAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default);
}
