using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Application.Features.Quizzes.Publish;

public sealed class PublishQuizUseCase : IPublishQuizUseCase
{
    private readonly IUserRepository _userRepository;
    private readonly IQuizPublishRepository _quizPublishRepository;

    public PublishQuizUseCase(
        IUserRepository userRepository,
        IQuizPublishRepository quizPublishRepository)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _quizPublishRepository = quizPublishRepository ?? throw new ArgumentNullException(nameof(quizPublishRepository));
    }

    public async Task<PublishQuizResult> ExecuteAsync(
        PublishQuizCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.TeacherId <= 0)
        {
            return PublishQuizResult.Forbidden();
        }

        var caller = await _userRepository.FindByIdAsync(command.TeacherId, cancellationToken);
        if (caller is null || caller.Role != UserRole.Teacher)
        {
            return PublishQuizResult.Forbidden();
        }

        if (command.QuizId <= 0)
        {
            return PublishQuizResult.QuizNotFound();
        }

        var quiz = await _quizPublishRepository.GetQuizWithQuestionsAsync(command.QuizId, cancellationToken);
        if (quiz is null)
        {
            return PublishQuizResult.QuizNotFound();
        }

        if (quiz.TeacherId != command.TeacherId)
        {
            return PublishQuizResult.Forbidden();
        }

        if (quiz.Status == QuizStatus.Published)
        {
            return PublishQuizResult.AlreadyPublished();
        }

        try
        {
            quiz.Publish();
        }
        catch (InvalidOperationException exception)
        {
            return PublishQuizResult.InvalidQuiz(exception.Message);
        }

        var publishedAtUtc = quiz.PublishedAtUtc!.Value;
        var marked = await _quizPublishRepository.MarkPublishedAsync(
            command.TeacherId,
            command.QuizId,
            publishedAtUtc,
            cancellationToken);

        if (!marked)
        {
            return PublishQuizResult.AlreadyPublished();
        }

        return PublishQuizResult.Success(quiz.QuizId, quiz.Title, publishedAtUtc);
    }
}
