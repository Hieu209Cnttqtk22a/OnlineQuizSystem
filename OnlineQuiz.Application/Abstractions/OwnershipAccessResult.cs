namespace OnlineQuiz.Application.Abstractions;

public enum OwnershipAccessStatus
{
    Allowed = 1,
    Forbidden = 2,
    NotFound = 3
}

public sealed record OwnershipAccessResult
{
    private OwnershipAccessResult(OwnershipAccessStatus status, int? quizId)
    {
        Status = status;
        QuizId = quizId;
    }

    public OwnershipAccessStatus Status { get; }

    public int? QuizId { get; }

    public bool IsAllowed => Status == OwnershipAccessStatus.Allowed;

    public static OwnershipAccessResult Allowed(int quizId)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quizId);
        return new OwnershipAccessResult(OwnershipAccessStatus.Allowed, quizId);
    }

    public static OwnershipAccessResult Forbidden() => new(OwnershipAccessStatus.Forbidden, null);

    public static OwnershipAccessResult NotFound() => new(OwnershipAccessStatus.NotFound, null);
}
