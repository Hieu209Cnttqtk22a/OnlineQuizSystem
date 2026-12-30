using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Domain.Entities;

public sealed class Quiz
{
    private const int MaxTitleLength = 120;

    private Quiz()
    {
    }

    private Quiz(int teacherId, string title)
    {
        if (teacherId <= 0)
        {
            throw new ArgumentException("Teacher id must be positive.", nameof(teacherId));
        }

        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length < 1)
        {
            throw new ArgumentException("Quiz title must contain at least 1 non-whitespace character.", nameof(title));
        }

        if (trimmedTitle.Length > MaxTitleLength)
        {
            throw new ArgumentException($"Quiz title must be {MaxTitleLength} characters or fewer.", nameof(title));
        }

        TeacherId = teacherId;
        Title = trimmedTitle;
        Status = QuizStatus.Draft;
        CreatedAtUtc = DateTime.UtcNow;
    }

    public static Quiz CreateDraft(int teacherId, string title) => new(teacherId, title);

    public int QuizId { get; private set; }

    public int TeacherId { get; private set; }

    public string Title { get; private set; } = string.Empty;

    public QuizStatus Status { get; private set; }

    public DateTime CreatedAtUtc { get; private set; }

    public DateTime? PublishedAtUtc { get; private set; }
}
