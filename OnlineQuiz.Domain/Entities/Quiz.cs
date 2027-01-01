using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Domain.Entities;

public sealed class Quiz
{
    private readonly List<Question> _questions = [];

    private Quiz()
    {
    }

    private Quiz(int teacherId, string title, DateTime createdAtUtc)
    {
        TeacherId = teacherId;
        Title = title;
        Status = QuizStatus.Draft;
        CreatedAtUtc = createdAtUtc;
        PublishedAtUtc = null;
    }

    public int QuizId { get; private set; }

    public int TeacherId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public QuizStatus Status { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? PublishedAtUtc { get; private set; }

    public User? Teacher { get; private set; }

    public IReadOnlyCollection<Question> Questions => _questions;

    public static Quiz CreateDraft(int teacherId, string title, DateTime? createdAtUtc = null)
    {
        if (teacherId <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(teacherId), "Teacher ID must be positive.");
        }

        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length < 1)
        {
            throw new ArgumentException("Quiz title must contain at least 1 character after trimming.", nameof(title));
        }

        var normalizedCreatedAt = createdAtUtc.HasValue
            ? NormalizeUtc(createdAtUtc.Value)
            : DateTime.UtcNow;

        return new Quiz(teacherId, trimmedTitle, normalizedCreatedAt);
    }

    private static DateTime NormalizeUtc(DateTime value)
    {
        return value.Kind switch
        {
            DateTimeKind.Utc => value,
            DateTimeKind.Local => value.ToUniversalTime(),
            _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
        };
    }
}
