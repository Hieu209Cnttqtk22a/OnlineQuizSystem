using OnlineQuizSystem.Services.Abstractions;

namespace OnlineQuizSystem.Services.InMemory;

public sealed class InMemoryQuizUiStore : ITeacherQuizUiService
{
    public sealed class ChoiceRecord
    {
        public int ChoiceId { get; init; }
        public string Label { get; init; } = string.Empty;
        public string ChoiceText { get; set; } = string.Empty;
        public bool IsCorrect { get; set; }
    }

    public sealed class QuestionRecord
    {
        public int QuestionId { get; init; }
        public int QuizId { get; init; }
        public int QuestionNo { get; init; }
        public string Stem { get; set; } = string.Empty;
        public List<ChoiceRecord> Choices { get; } = [];
    }

    public sealed class QuizRecord
    {
        public int QuizId { get; init; }
        public int TeacherId { get; init; }
        public string Title { get; init; } = string.Empty;
        public string Status { get; set; } = QuizStatusNames.Draft;
        public DateTimeOffset CreatedAtUtc { get; init; }
        public DateTimeOffset UpdatedAtUtc { get; set; }
        public DateTimeOffset? PublishedAtUtc { get; set; }
        public List<QuestionRecord> Questions { get; } = [];
    }

    public sealed class AttemptRecord
    {
        public int AttemptId { get; init; }
        public int QuizId { get; init; }
        public int StudentId { get; init; }
        public string StudentUsername { get; init; } = string.Empty;
        public string StudentFullName { get; init; } = string.Empty;
        public string Status { get; set; } = AttemptStatusNames.InProgress;
        public Dictionary<int, int> SelectedChoicesByQuestionId { get; } = [];
        public int? CorrectCount { get; set; }
        public int? TotalCount { get; set; }
        public decimal? ScorePct { get; set; }
        public DateTimeOffset StartedAtUtc { get; init; }
        public DateTimeOffset? SubmittedAtUtc { get; set; }
        public DateTimeOffset? GradedAtUtc { get; set; }
    }

    private readonly object _sync = new();
    private readonly List<QuizRecord> _quizzes = [];
    private readonly List<AttemptRecord> _attempts = [];
    private int _nextQuizId = 1;
    private int _nextQuestionId = 1;
    private int _nextChoiceId = 1;
    private int _nextAttemptId = 1;

    public InMemoryQuizUiStore()
    {
        SeedDefaultFixtures();
    }

    public object SyncRoot => _sync;
    public List<QuizRecord> Quizzes => _quizzes;
    public List<AttemptRecord> Attempts => _attempts;

    public int AllocateQuizId() => _nextQuizId++;
    public int AllocateQuestionId() => _nextQuestionId++;
    public int AllocateChoiceId() => _nextChoiceId++;
    public int AllocateAttemptId() => _nextAttemptId++;

    public Task<TeacherDashboardData> GetTeacherDashboardAsync(
        int teacherId,
        string? statusFilter = null,
        string? searchQuery = null,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var owned = _quizzes
                .Where(q => q.TeacherId == teacherId)
                .OrderByDescending(q => q.UpdatedAtUtc)
                .ThenByDescending(q => q.QuizId)
                .ToList();

            var totalCount = owned.Count;
            var publishedCount = owned.Count(q => q.Status == QuizStatusNames.Published);
            var draftCount = totalCount - publishedCount;

            var ownedQuizIds = owned.Select(q => q.QuizId).ToHashSet();
            var gradedAttemptsCount = _attempts.Count(a =>
                ownedQuizIds.Contains(a.QuizId) && a.Status == AttemptStatusNames.Graded);

            IEnumerable<QuizRecord> filtered = owned;

            if (string.Equals(statusFilter, QuizStatusNames.Published, StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(q => q.Status == QuizStatusNames.Published);
            }
            else if (string.Equals(statusFilter, QuizStatusNames.Draft, StringComparison.OrdinalIgnoreCase))
            {
                filtered = filtered.Where(q => q.Status == QuizStatusNames.Draft);
            }

            var trimmedSearch = searchQuery?.Trim();
            if (!string.IsNullOrEmpty(trimmedSearch))
            {
                filtered = filtered.Where(q =>
                    q.Title.Contains(trimmedSearch, StringComparison.OrdinalIgnoreCase));
            }

            var items = filtered
                .Select(q => new TeacherQuizSummaryItem(
                    q.QuizId,
                    q.Title,
                    q.Status,
                    q.Questions.Count,
                    q.UpdatedAtUtc))
                .ToList();

            return Task.FromResult(new TeacherDashboardData(
                items,
                totalCount,
                publishedCount,
                draftCount,
                gradedAttemptsCount));
        }
    }

    public Task<CreateDraftQuizUiResult> CreateDraftQuizAsync(
        int teacherId,
        string title,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (teacherId <= 0)
        {
            return Task.FromResult(CreateDraftQuizUiResult.Failure("You must be signed in as a Teacher to create a quiz."));
        }

        var trimmedTitle = title?.Trim() ?? string.Empty;
        if (trimmedTitle.Length < 1)
        {
            return Task.FromResult(CreateDraftQuizUiResult.Failure("Enter a quiz title."));
        }

        if (trimmedTitle.Length > 120)
        {
            return Task.FromResult(CreateDraftQuizUiResult.Failure("Quiz title must be 120 characters or fewer."));
        }

        lock (_sync)
        {
            var now = DateTimeOffset.UtcNow;
            var quiz = new QuizRecord
            {
                QuizId = AllocateQuizId(),
                TeacherId = teacherId,
                Title = trimmedTitle,
                Status = QuizStatusNames.Draft,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };

            _quizzes.Add(quiz);
            return Task.FromResult(CreateDraftQuizUiResult.Success(quiz.QuizId));
        }
    }

    private void SeedDefaultFixtures()
    {
        var now = DateTimeOffset.UtcNow;

        var mathQuiz = new QuizRecord
        {
            QuizId = AllocateQuizId(),
            TeacherId = 1,
            Title = "Week 1 Math Quiz",
            Status = QuizStatusNames.Published,
            CreatedAtUtc = now.AddDays(-7),
            UpdatedAtUtc = now.AddDays(-4),
            PublishedAtUtc = now.AddDays(-4)
        };
        AddCompleteQuestion(mathQuiz, "Solve for x: 2x + 5 = 13.", "3", "4", "6", "9", "B");
        AddCompleteQuestion(mathQuiz, "What is the slope of y = 3x - 2?", "-2", "-3", "2", "3", "D");
        AddCompleteQuestion(mathQuiz, "Simplify 3(x + 2) - x.", "2x + 6", "2x + 2", "3x + 6", "4x + 6", "A");
        AddCompleteQuestion(mathQuiz, "Which expression is equivalent to x^2 - 9?", "(x - 9)(x + 1)", "(x - 3)^2", "(x - 3)(x + 3)", "(x + 3)^2", "C");
        AddCompleteQuestion(mathQuiz, "What is the y-intercept of y = -2x + 7?", "-2", "2", "5", "7", "D");
        _quizzes.Add(mathQuiz);

        var incompleteDraft = new QuizRecord
        {
            QuizId = AllocateQuizId(),
            TeacherId = 1,
            Title = "Q",
            Status = QuizStatusNames.Draft,
            CreatedAtUtc = now.AddDays(-5),
            UpdatedAtUtc = now.AddDays(-5)
        };
        var partialQuestion = new QuestionRecord
        {
            QuestionId = AllocateQuestionId(),
            QuizId = incompleteDraft.QuizId,
            QuestionNo = 1,
            Stem = "Which organelle produces most ATP in a eukaryotic cell?"
        };
        partialQuestion.Choices.Add(new ChoiceRecord { ChoiceId = AllocateChoiceId(), Label = "A", ChoiceText = "Nucleus", IsCorrect = false });
        partialQuestion.Choices.Add(new ChoiceRecord { ChoiceId = AllocateChoiceId(), Label = "B", ChoiceText = "Mitochondrion", IsCorrect = true });
        partialQuestion.Choices.Add(new ChoiceRecord { ChoiceId = AllocateChoiceId(), Label = "C", ChoiceText = "Golgi apparatus", IsCorrect = false });
        incompleteDraft.Questions.Add(partialQuestion);
        _quizzes.Add(incompleteDraft);

        var emptyDraft = new QuizRecord
        {
            QuizId = AllocateQuizId(),
            TeacherId = 1,
            Title = "Cell Biology Fundamentals",
            Status = QuizStatusNames.Draft,
            CreatedAtUtc = now.AddDays(-3),
            UpdatedAtUtc = now.AddDays(-3)
        };
        _quizzes.Add(emptyDraft);

        var teacherTwoQuiz = new QuizRecord
        {
            QuizId = AllocateQuizId(),
            TeacherId = 2,
            Title = "Teacher Two Private Draft",
            Status = QuizStatusNames.Draft,
            CreatedAtUtc = now.AddDays(-2),
            UpdatedAtUtc = now.AddDays(-2)
        };
        AddCompleteQuestion(teacherTwoQuiz, "What is the capital of France?", "Lyon", "Paris", "Marseille", "Nice", "B");
        _quizzes.Add(teacherTwoQuiz);

        var teacherTwoPublished = new QuizRecord
        {
            QuizId = AllocateQuizId(),
            TeacherId = 2,
            Title = "World History Essentials",
            Status = QuizStatusNames.Published,
            CreatedAtUtc = now.AddDays(-6),
            UpdatedAtUtc = now.AddDays(-6),
            PublishedAtUtc = now.AddDays(-6)
        };
        AddCompleteQuestion(teacherTwoPublished, "Which industry mechanized early in Britain?", "Aviation", "Photography", "Textiles", "Telecommunications", "C");
        _quizzes.Add(teacherTwoPublished);

        SeedGradedAttempt(mathQuiz, 3, "student1", "Alex Rivera", [1, 3, 0, 2, 0], now.AddDays(-2));
        SeedGradedAttempt(mathQuiz, 3, "student1", "Alex Rivera", [1, 3, 0, 2, 3], now.AddDays(-1));
        SeedGradedAttempt(mathQuiz, 4, "student2", "Jordan Lee", [1, 3, 0, 0, 0], now.AddHours(-12));
    }

    private void AddCompleteQuestion(
        QuizRecord quiz,
        string stem,
        string choiceA,
        string choiceB,
        string choiceC,
        string choiceD,
        string correctLabel)
    {
        var question = new QuestionRecord
        {
            QuestionId = AllocateQuestionId(),
            QuizId = quiz.QuizId,
            QuestionNo = quiz.Questions.Count + 1,
            Stem = stem
        };

        var pairs = new[]
        {
            ("A", choiceA),
            ("B", choiceB),
            ("C", choiceC),
            ("D", choiceD)
        };

        foreach (var (label, text) in pairs)
        {
            question.Choices.Add(new ChoiceRecord
            {
                ChoiceId = AllocateChoiceId(),
                Label = label,
                ChoiceText = text,
                IsCorrect = string.Equals(label, correctLabel, StringComparison.OrdinalIgnoreCase)
            });
        }

        quiz.Questions.Add(question);
    }

    private void SeedGradedAttempt(
        QuizRecord quiz,
        int studentId,
        string username,
        string fullName,
        int[] selectedIndices,
        DateTimeOffset completedAtUtc)
    {
        var attempt = new AttemptRecord
        {
            AttemptId = AllocateAttemptId(),
            QuizId = quiz.QuizId,
            StudentId = studentId,
            StudentUsername = username,
            StudentFullName = fullName,
            Status = AttemptStatusNames.Graded,
            StartedAtUtc = completedAtUtc.AddMinutes(-10),
            SubmittedAtUtc = completedAtUtc.AddSeconds(-2),
            GradedAtUtc = completedAtUtc
        };

        var correct = 0;
        for (var i = 0; i < quiz.Questions.Count && i < selectedIndices.Length; i++)
        {
            var question = quiz.Questions[i];
            var choice = question.Choices[selectedIndices[i]];
            attempt.SelectedChoicesByQuestionId[question.QuestionId] = choice.ChoiceId;
            if (choice.IsCorrect)
            {
                correct++;
            }
        }

        var total = quiz.Questions.Count;
        attempt.CorrectCount = correct;
        attempt.TotalCount = total;
        attempt.ScorePct = total > 0
            ? Math.Round(correct * 100m / total, 2, MidpointRounding.AwayFromZero)
            : 0m;

        _attempts.Add(attempt);
    }
}
