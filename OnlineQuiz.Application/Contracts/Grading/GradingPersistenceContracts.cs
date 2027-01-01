namespace OnlineQuiz.Application.Contracts.Grading;

public enum GradingPersistenceStatus
{
    Graded = 1,
    AlreadyGraded = 2,
    NotFound = 3,
    InvalidState = 4
}

public sealed record GradedAttemptSnapshot(
    int AttemptId,
    int CorrectCount,
    int TotalCount,
    decimal ScorePct,
    DateTime GradedAtUtc);

public sealed record GradingPersistenceResult
{
    private GradingPersistenceResult(
        GradingPersistenceStatus status,
        GradedAttemptSnapshot? snapshot,
        string? errorMessage)
    {
        Status = status;
        Snapshot = snapshot;
        ErrorMessage = errorMessage;
    }

    public GradingPersistenceStatus Status { get; }

    public GradedAttemptSnapshot? Snapshot { get; }

    public string? ErrorMessage { get; }

    public bool Succeeded => Status == GradingPersistenceStatus.Graded;

    public static GradingPersistenceResult Graded(GradedAttemptSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(snapshot.AttemptId);
        return new GradingPersistenceResult(GradingPersistenceStatus.Graded, snapshot, null);
    }

    public static GradingPersistenceResult AlreadyGraded(GradedAttemptSnapshot existingSnapshot)
    {
        ArgumentNullException.ThrowIfNull(existingSnapshot);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(existingSnapshot.AttemptId);
        return new GradingPersistenceResult(
            GradingPersistenceStatus.AlreadyGraded,
            existingSnapshot,
            "Attempt has already been graded.");
    }

    public static GradingPersistenceResult NotFound()
        => new(GradingPersistenceStatus.NotFound, null, "Attempt was not found.");

    public static GradingPersistenceResult InvalidState(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Reason is required.", nameof(reason));
        }

        return new GradingPersistenceResult(GradingPersistenceStatus.InvalidState, null, reason.Trim());
    }
}
