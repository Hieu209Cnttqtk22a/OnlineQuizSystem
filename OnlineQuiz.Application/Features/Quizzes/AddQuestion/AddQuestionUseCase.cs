using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Application.Features.Quizzes.AddQuestion;

public sealed class AddQuestionUseCase : IAddQuestionUseCase
{
    private readonly IUserRepository _userRepository;
    private readonly ITeacherQuizOwnershipGuard _ownershipGuard;
    private readonly IQuestionChoiceRepository _questionChoiceRepository;

    public AddQuestionUseCase(
        IUserRepository userRepository,
        ITeacherQuizOwnershipGuard ownershipGuard,
        IQuestionChoiceRepository questionChoiceRepository)
    {
        _userRepository = userRepository ?? throw new ArgumentNullException(nameof(userRepository));
        _ownershipGuard = ownershipGuard ?? throw new ArgumentNullException(nameof(ownershipGuard));
        _questionChoiceRepository = questionChoiceRepository ?? throw new ArgumentNullException(nameof(questionChoiceRepository));
    }

    public async Task<AddQuestionResult> ExecuteAsync(
        AddQuestionCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        if (command.TeacherId <= 0)
        {
            return AddQuestionResult.Forbidden();
        }

        var caller = await _userRepository.FindByIdAsync(command.TeacherId, cancellationToken);
        if (caller is null || caller.Role != UserRole.Teacher)
        {
            return AddQuestionResult.Forbidden();
        }

        if (command.QuizId <= 0)
        {
            return AddQuestionResult.QuizNotFound();
        }

        var ownership = await _ownershipGuard.EnsureOwnsQuizAsync(command.TeacherId, command.QuizId, cancellationToken);
        if (ownership.Status == OwnershipAccessStatus.Forbidden)
        {
            return AddQuestionResult.Forbidden();
        }

        if (ownership.Status == OwnershipAccessStatus.NotFound)
        {
            return AddQuestionResult.QuizNotFound();
        }

        var quiz = await _ownershipGuard.FindOwnedQuizAsync(command.TeacherId, command.QuizId, cancellationToken);
        if (quiz is null)
        {
            return AddQuestionResult.QuizNotFound();
        }

        if (quiz.Status != QuizStatus.Draft)
        {
            return AddQuestionResult.QuizNotDraft();
        }

        var trimmedStem = command.Stem?.Trim() ?? string.Empty;
        if (trimmedStem.Length < 1)
        {
            return AddQuestionResult.ValidationFailure(AddQuestionResult.EmptyStemMessage);
        }

        var choiceInputs = new (ChoiceLabel Label, string? RawText)[]
        {
            (ChoiceLabel.A, command.ChoiceAText),
            (ChoiceLabel.B, command.ChoiceBText),
            (ChoiceLabel.C, command.ChoiceCText),
            (ChoiceLabel.D, command.ChoiceDText)
        };

        var trimmedTexts = new Dictionary<ChoiceLabel, string>(choiceInputs.Length);
        foreach (var (label, rawText) in choiceInputs)
        {
            var trimmedText = rawText?.Trim() ?? string.Empty;
            if (trimmedText.Length < 1)
            {
                return AddQuestionResult.ValidationFailure(AddQuestionResult.ChoiceTextMessage(label));
            }

            trimmedTexts[label] = trimmedText;
        }

        var correctLabel = command.CorrectLabel;
        if (correctLabel is null || !Enum.IsDefined(correctLabel.Value))
        {
            return AddQuestionResult.ValidationFailure(AddQuestionResult.CorrectLabelMessage);
        }

        var correctKey = correctLabel.Value;
        var choices = choiceInputs
            .Select(input => Choice.Create(input.Label, trimmedTexts[input.Label], input.Label == correctKey))
            .ToArray();

        var questionNo = await _questionChoiceRepository.GetNextQuestionNoAsync(
            command.TeacherId,
            command.QuizId,
            cancellationToken);
        var question = Question.CreateWithFourChoices(command.QuizId, questionNo, trimmedStem, choices);
        var persisted = await _questionChoiceRepository.AddQuestionWithChoicesAsync(
            command.TeacherId,
            question,
            cancellationToken);

        return AddQuestionResult.Success(
            persisted.QuestionId,
            persisted.QuizId,
            persisted.QuestionNo,
            persisted.Stem);
    }
}
