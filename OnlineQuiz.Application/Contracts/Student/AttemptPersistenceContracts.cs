namespace OnlineQuiz.Application.Contracts.Student;

public sealed record SelectedAnswerInput(int QuestionId, int ChoiceId);

public enum AttemptStartStatus
{
    Started = 1,
    Forbidden = 2,
    QuizNotPublished = 3,
    InProgressAlreadyExists = 4
}

public sealed record AttemptStartResult
{
    private AttemptStartResult(AttemptStartStatus status, int? attemptId, string? errorMessage)
    {
        Status = status;
        AttemptId = attemptId;
        ErrorMessage = errorMessage;
    }

    public AttemptStartStatus Status { get; }

    public int? AttemptId { get; }

    public string? ErrorMessage { get; }

    public bool Succeeded => Status == AttemptStartStatus.Started;

    public static AttemptStartResult Started(int attemptId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attemptId);
        return new AttemptStartResult(AttemptStartStatus.Started, attemptId, null);
    }

    public static AttemptStartResult Forbidden()
        => new(AttemptStartStatus.Forbidden, null, "Only Student accounts can start a quiz attempt.");

    public static AttemptStartResult QuizNotPublished()
        => new(AttemptStartStatus.QuizNotPublished, null, "Quiz is not Published and cannot be attempted.");

    public static AttemptStartResult InProgressAlreadyExists(int existingAttemptId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(existingAttemptId);
        return new AttemptStartResult(
            AttemptStartStatus.InProgressAlreadyExists,
            existingAttemptId,
            "An In Progress attempt already exists for this quiz.");
    }
}

public enum AttemptSubmitStatus
{
    Submitted = 1,
    NotFound = 2,
    Forbidden = 3,
    InvalidState = 4,
    InvalidAnswers = 5
}

public sealed record AttemptSubmitResult
{
    private AttemptSubmitResult(
        AttemptSubmitStatus status,
        int? attemptId,
        int answerCount,
        DateTime? submittedAtUtc,
        string? errorMessage)
    {
        Status = status;
        AttemptId = attemptId;
        AnswerCount = answerCount;
        SubmittedAtUtc = submittedAtUtc;
        ErrorMessage = errorMessage;
    }

    public AttemptSubmitStatus Status { get; }

    public int? AttemptId { get; }

    public int AnswerCount { get; }

    public DateTime? SubmittedAtUtc { get; }

    public string? ErrorMessage { get; }

    public bool Succeeded => Status == AttemptSubmitStatus.Submitted;

    public static AttemptSubmitResult Submitted(int attemptId, int answerCount, DateTime submittedAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(attemptId);
        ArgumentOutOfRangeException.ThrowIfNegative(answerCount);
        return new AttemptSubmitResult(AttemptSubmitStatus.Submitted, attemptId, answerCount, submittedAtUtc, null);
    }

    public static AttemptSubmitResult NotFound()
        => new(AttemptSubmitStatus.NotFound, null, 0, null, "Attempt was not found.");

    public static AttemptSubmitResult Forbidden()
        => new(AttemptSubmitStatus.Forbidden, null, 0, null, "You do not have permission to submit this attempt.");

    public static AttemptSubmitResult InvalidState(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Reason is required.", nameof(reason));
        }

        return new AttemptSubmitResult(AttemptSubmitStatus.InvalidState, null, 0, null, reason.Trim());
    }

    public static AttemptSubmitResult InvalidAnswers(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Reason is required.", nameof(reason));
        }

        return new AttemptSubmitResult(AttemptSubmitStatus.InvalidAnswers, null, 0, null, reason.Trim());
    }
}
