using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Domain.Entities;

public sealed class Quiz
{
    private static readonly ChoiceLabel[] RequiredChoiceLabels =
    [
        ChoiceLabel.A,
        ChoiceLabel.B,
        ChoiceLabel.C,
        ChoiceLabel.D
    ];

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

    public void AddQuestion(Question question)
    {
        ArgumentNullException.ThrowIfNull(question);

        if (Status == QuizStatus.Published)
        {
            throw new InvalidOperationException("LOCK_VIOLATION: Cannot add questions to a Published quiz.");
        }

        if (QuizId > 0 && question.QuizId != QuizId)
        {
            throw new InvalidOperationException("Question does not belong to this quiz.");
        }

        if (_questions.Any(existing => existing.QuestionNo == question.QuestionNo))
        {
            throw new InvalidOperationException($"Question number {question.QuestionNo} already exists in this quiz.");
        }

        _questions.Add(question);
    }

    public void Publish(DateTime? publishedAtUtc = null)
    {
        if (Status == QuizStatus.Published)
        {
            throw new InvalidOperationException("LOCK_VIOLATION: Quiz is already Published.");
        }

        if (_questions.Count < 1)
        {
            throw new InvalidOperationException("PUBLISH_INVALID: Quiz must contain at least 1 complete question before publishing.");
        }

        foreach (var question in _questions)
        {
            if (question.Choices.Count != RequiredChoiceLabels.Length)
            {
                throw new InvalidOperationException(
                    $"PUBLISH_INVALID: Question {question.QuestionNo} must have exactly 4 choices (A-D).");
            }

            var labels = question.Choices
                .Select(choice => choice.Label)
                .OrderBy(label => label)
                .ToArray();

            if (!labels.SequenceEqual(RequiredChoiceLabels))
            {
                throw new InvalidOperationException(
                    $"PUBLISH_INVALID: Question {question.QuestionNo} must cover distinct choice labels A, B, C, and D.");
            }

            if (question.Choices.Count(choice => choice.IsCorrect) != 1)
            {
                throw new InvalidOperationException(
                    $"PUBLISH_INVALID: Question {question.QuestionNo} must have exactly 1 correct choice.");
            }
        }

        Status = QuizStatus.Published;
        PublishedAtUtc = publishedAtUtc.HasValue
            ? NormalizeUtc(publishedAtUtc.Value)
            : DateTime.UtcNow;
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
