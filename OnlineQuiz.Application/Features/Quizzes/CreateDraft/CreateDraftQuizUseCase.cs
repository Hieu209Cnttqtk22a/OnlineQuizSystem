using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Application.Features.Quizzes.CreateDraft;

public sealed class CreateDraftQuizUseCase : ICreateDraftQuizUseCase
{
    private const int MaxTitleLength = 120;

    private readonly IQuizRepository _quizRepository;
    private readonly ICurrentUser _currentUser;

    public CreateDraftQuizUseCase(IQuizRepository quizRepository, ICurrentUser currentUser)
    {
        _quizRepository = quizRepository;
        _currentUser = currentUser;
    }

    public async Task<CreateDraftQuizResult> ExecuteAsync(
        CreateDraftQuizCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        var teacherId = _currentUser.UserId;
        if (!_currentUser.IsAuthenticated
            || !string.Equals(_currentUser.Role, nameof(UserRole.Teacher), StringComparison.Ordinal)
            || teacherId is null
            || teacherId <= 0)
        {
            return CreateDraftQuizResult.Forbidden();
        }

        var title = command.Title?.Trim() ?? string.Empty;
        if (title.Length < 1)
        {
            return CreateDraftQuizResult.Validation("Enter a quiz title.");
        }

        if (title.Length > MaxTitleLength)
        {
            return CreateDraftQuizResult.Validation("Quiz title must be 120 characters or fewer.");
        }

        var quiz = Quiz.CreateDraft(teacherId.Value, title);
        var quizId = await _quizRepository.AddAsync(quiz, cancellationToken);
        return CreateDraftQuizResult.Success(quizId);
    }
}
