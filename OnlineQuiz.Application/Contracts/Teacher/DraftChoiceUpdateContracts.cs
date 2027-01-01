using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Application.Contracts.Teacher;

public sealed record DraftChoiceUpdateInput(ChoiceLabel Label, string ChoiceText);

public sealed record DraftQuestionUpdateRequest(
    int QuestionId,
    string? UpdatedStem,
    IReadOnlyCollection<DraftChoiceUpdateInput> Choices,
    ChoiceLabel CorrectLabel);

public enum DraftChoiceUpdateStatus
{
    Updated = 1,
    NotFound = 2,
    Forbidden = 3,
    QuizPublishedLocked = 4,
    InvalidInput = 5
}

public sealed record DraftChoiceUpdateResult
{
    private DraftChoiceUpdateResult(
        DraftChoiceUpdateStatus status,
        int? questionId,
        ChoiceLabel? correctLabel,
        string? errorMessage)
    {
        Status = status;
        QuestionId = questionId;
        CorrectLabel = correctLabel;
        ErrorMessage = errorMessage;
    }

    public DraftChoiceUpdateStatus Status { get; }

    public int? QuestionId { get; }

    public ChoiceLabel? CorrectLabel { get; }

    public string? ErrorMessage { get; }

    public bool Succeeded => Status == DraftChoiceUpdateStatus.Updated;

    public static DraftChoiceUpdateResult Updated(int questionId, ChoiceLabel correctLabel)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(questionId);
        if (!Enum.IsDefined(correctLabel))
        {
            throw new ArgumentOutOfRangeException(nameof(correctLabel), "Correct label must be A, B, C, or D.");
        }

        return new DraftChoiceUpdateResult(DraftChoiceUpdateStatus.Updated, questionId, correctLabel, null);
    }

    public static DraftChoiceUpdateResult NotFound()
        => new(DraftChoiceUpdateStatus.NotFound, null, null, "Question was not found.");

    public static DraftChoiceUpdateResult Forbidden()
        => new(DraftChoiceUpdateStatus.Forbidden, null, null, "You do not have permission to edit this quiz.");

    public static DraftChoiceUpdateResult QuizPublishedLocked()
        => new(DraftChoiceUpdateStatus.QuizPublishedLocked, null, null, "LOCK_VIOLATION: Published quiz cannot be edited.");

    public static DraftChoiceUpdateResult InvalidInput(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Reason is required.", nameof(reason));
        }

        return new DraftChoiceUpdateResult(DraftChoiceUpdateStatus.InvalidInput, null, null, reason.Trim());
    }
}
