namespace OnlineQuiz.Application.Abstractions;

public enum QuizPublishPersistenceStatus
{
    Published = 1,
    NotFound = 2,
    Forbidden = 3,
    AlreadyPublished = 4,
    InvalidQuiz = 5
}

public sealed record QuizPublishPersistenceResult
{
    private QuizPublishPersistenceResult(
        QuizPublishPersistenceStatus status,
        int? quizId,
        DateTime? publishedAtUtc,
        string? errorMessage)
    {
        Status = status;
        QuizId = quizId;
        PublishedAtUtc = publishedAtUtc;
        ErrorMessage = errorMessage;
    }

    public QuizPublishPersistenceStatus Status { get; }

    public int? QuizId { get; }

    public DateTime? PublishedAtUtc { get; }

    public string? ErrorMessage { get; }

    public bool Succeeded => Status == QuizPublishPersistenceStatus.Published;

    public static QuizPublishPersistenceResult Published(int quizId, DateTime publishedAtUtc)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(quizId);
        return new QuizPublishPersistenceResult(QuizPublishPersistenceStatus.Published, quizId, publishedAtUtc, null);
    }

    public static QuizPublishPersistenceResult NotFound()
        => new(QuizPublishPersistenceStatus.NotFound, null, null, "Quiz was not found.");

    public static QuizPublishPersistenceResult Forbidden()
        => new(QuizPublishPersistenceStatus.Forbidden, null, null, "You do not have permission to publish this quiz.");

    public static QuizPublishPersistenceResult AlreadyPublished()
        => new(QuizPublishPersistenceStatus.AlreadyPublished, null, null, "Quiz is already Published.");

    public static QuizPublishPersistenceResult InvalidQuiz(string reason)
    {
        if (string.IsNullOrWhiteSpace(reason))
        {
            throw new ArgumentException("Invalid quiz reason is required.", nameof(reason));
        }

        return new QuizPublishPersistenceResult(QuizPublishPersistenceStatus.InvalidQuiz, null, null, reason.Trim());
    }
}
