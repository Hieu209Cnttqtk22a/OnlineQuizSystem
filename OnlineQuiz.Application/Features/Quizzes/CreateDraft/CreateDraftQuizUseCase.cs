using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Application.Features.Quizzes.CreateDraft;

public sealed class CreateDraftQuizUseCase : ICreateDraftQuizUseCase
{
    public const int MaxTitleLength = 200;

    private readonly IUserRepository _userRepository;
    private readonly IQuizRepository _quizRepository;

    public CreateDraftQuizUseCase(IUserRepository userRepository, IQuizRepository quizRepository)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _quizRepository = quizRepository ?? throw new ArgumentNullException(nameof(quizRepository));
    }

    public async Task<CreateDraftQuizResult> ExecuteAsync(
        CreateDraftQuizCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.TeacherId <= 0)
        {
            return CreateDraftQuizResult.Forbidden();
        }

        var caller = await _userRepository.FindByIdAsync(command.TeacherId, cancellationToken);
        if (caller is null || caller.Role != UserRole.Teacher)
        {
            return CreateDraftQuizResult.Forbidden();
        }

        var trimmedTitle = command.Title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length < 1)
        {
            return CreateDraftQuizResult.ValidationFailure(CreateDraftQuizResult.EmptyTitleMessage);
        }

        if (trimmedTitle.Length > MaxTitleLength)
        {
            return CreateDraftQuizResult.ValidationFailure(CreateDraftQuizResult.TitleTooLongMessage);
        }

        var draft = Quiz.CreateDraft(command.TeacherId, trimmedTitle);
        var persisted = await _quizRepository.AddAsync(draft, cancellationToken);

        return CreateDraftQuizResult.Success(
            persisted.QuizId,
            persisted.TeacherId,
            persisted.Title,
            persisted.Status,
            persisted.CreatedAtUtc);
    }
}
