using OnlineQuizSystem.Services.Abstractions;

namespace OnlineQuizSystem.Services.InMemory;

public sealed class InMemoryQuizUiStore : ITeacherQuizUiService, IStudentQuizUiService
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

    public Task<TeacherQuizDetail?> GetTeacherQuizDetailAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var quiz = _quizzes.FirstOrDefault(q => q.QuizId == quizId && q.TeacherId == teacherId);
            if (quiz is null)
            {
                return Task.FromResult<TeacherQuizDetail?>(null);
            }

            return Task.FromResult<TeacherQuizDetail?>(MapTeacherQuizDetail(quiz));
        }
    }

    public Task<TeacherMutationUiResult> AddMcqQuestionAsync(
        int teacherId,
        int quizId,
        AddMcqQuestionRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var stem = request.Stem?.Trim() ?? string.Empty;
        var optA = request.OptionA?.Trim() ?? string.Empty;
        var optB = request.OptionB?.Trim() ?? string.Empty;
        var optC = request.OptionC?.Trim() ?? string.Empty;
        var optD = request.OptionD?.Trim() ?? string.Empty;
        var correct = request.CorrectLabel?.Trim().ToUpperInvariant() ?? string.Empty;

        lock (_sync)
        {
            var quiz = _quizzes.FirstOrDefault(q => q.QuizId == quizId && q.TeacherId == teacherId);
            if (quiz is null)
            {
                return Task.FromResult(TeacherMutationUiResult.NotFound());
            }

            if (!string.Equals(quiz.Status, QuizStatusNames.Draft, StringComparison.Ordinal))
            {
                return Task.FromResult(TeacherMutationUiResult.Locked(
                    "Published quizzes and their answer keys are permanently locked."));
            }

            if (stem.Length < 1 || optA.Length < 1 || optB.Length < 1 || optC.Length < 1 || optD.Length < 1)
            {
                return Task.FromResult(TeacherMutationUiResult.Validation(
                    "Enter a question prompt and fill in all four options (A to D)."));
            }

            if (correct is not ("A" or "B" or "C" or "D"))
            {
                return Task.FromResult(TeacherMutationUiResult.Validation(
                    "Select exactly one correct answer (A, B, C, or D)."));
            }

            var nextQuestionNo = quiz.Questions.Count == 0
                ? 1
                : quiz.Questions.Max(q => q.QuestionNo) + 1;

            var question = new QuestionRecord
            {
                QuestionId = AllocateQuestionId(),
                QuizId = quiz.QuizId,
                QuestionNo = nextQuestionNo,
                Stem = stem
            };

            var options = new[]
            {
                ("A", optA),
                ("B", optB),
                ("C", optC),
                ("D", optD)
            };

            foreach (var (label, text) in options)
            {
                question.Choices.Add(new ChoiceRecord
                {
                    ChoiceId = AllocateChoiceId(),
                    Label = label,
                    ChoiceText = text,
                    IsCorrect = string.Equals(label, correct, StringComparison.Ordinal)
                });
            }

            quiz.Questions.Add(question);
            quiz.UpdatedAtUtc = DateTimeOffset.UtcNow;

            return Task.FromResult(TeacherMutationUiResult.Success(question.QuestionId));
        }
    }

    public Task<PublishReadinessResult?> GetPublishReadinessAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var quiz = _quizzes.FirstOrDefault(q => q.QuizId == quizId && q.TeacherId == teacherId);
            if (quiz is null)
            {
                return Task.FromResult<PublishReadinessResult?>(null);
            }

            var detail = MapTeacherQuizDetail(quiz);
            var issues = EvaluatePublishIssues(quiz);
            var canPublish = string.Equals(quiz.Status, QuizStatusNames.Draft, StringComparison.Ordinal)
                && issues.Count == 0;

            return Task.FromResult<PublishReadinessResult?>(new PublishReadinessResult(detail, canPublish, issues));
        }
    }

    public Task<PublishQuizUiResult> PublishQuizAsync(
        int teacherId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var quiz = _quizzes.FirstOrDefault(q => q.QuizId == quizId && q.TeacherId == teacherId);
            if (quiz is null)
            {
                return Task.FromResult(PublishQuizUiResult.NotFound());
            }

            if (!string.Equals(quiz.Status, QuizStatusNames.Draft, StringComparison.Ordinal))
            {
                return Task.FromResult(PublishQuizUiResult.Locked(
                    "This quiz has already been published and permanently locked."));
            }

            var issues = EvaluatePublishIssues(quiz);
            if (issues.Count > 0)
            {
                return Task.FromResult(PublishQuizUiResult.Invalid(issues));
            }

            var now = DateTimeOffset.UtcNow;
            quiz.Status = QuizStatusNames.Published;
            quiz.PublishedAtUtc = now;
            quiz.UpdatedAtUtc = now;

            return Task.FromResult(PublishQuizUiResult.Success());
        }
    }

    public Task<TeacherQuestionEditContext?> GetTeacherQuestionForEditAsync(
        int teacherId,
        int quizId,
        int questionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var quiz = _quizzes.FirstOrDefault(q => q.QuizId == quizId && q.TeacherId == teacherId);
            if (quiz is null)
            {
                return Task.FromResult<TeacherQuestionEditContext?>(null);
            }

            var question = quiz.Questions.FirstOrDefault(q => q.QuestionId == questionId);
            if (question is null)
            {
                return Task.FromResult<TeacherQuestionEditContext?>(null);
            }

            var mappedQuestion = new TeacherQuestionItem(
                question.QuestionId,
                question.QuestionNo,
                question.Stem,
                question.Choices
                    .OrderBy(c => c.Label, StringComparer.Ordinal)
                    .Select(c => new TeacherChoiceItem(c.ChoiceId, c.Label, c.ChoiceText, c.IsCorrect))
                    .ToList());

            return Task.FromResult<TeacherQuestionEditContext?>(new TeacherQuestionEditContext(
                quiz.QuizId,
                quiz.Title,
                quiz.Status,
                mappedQuestion));
        }
    }

    public Task<TeacherMutationUiResult> UpdateDraftQuestionAsync(
        int teacherId,
        int quizId,
        int questionId,
        UpdateDraftQuestionRequest request,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var stem = request.Stem?.Trim() ?? string.Empty;
        var optA = request.OptionA?.Trim() ?? string.Empty;
        var optB = request.OptionB?.Trim() ?? string.Empty;
        var optC = request.OptionC?.Trim() ?? string.Empty;
        var optD = request.OptionD?.Trim() ?? string.Empty;
        var correct = request.CorrectLabel?.Trim().ToUpperInvariant() ?? string.Empty;

        lock (_sync)
        {
            var quiz = _quizzes.FirstOrDefault(q => q.QuizId == quizId && q.TeacherId == teacherId);
            if (quiz is null)
            {
                return Task.FromResult(TeacherMutationUiResult.NotFound());
            }

            var question = quiz.Questions.FirstOrDefault(q => q.QuestionId == questionId);
            if (question is null)
            {
                return Task.FromResult(TeacherMutationUiResult.NotFound());
            }

            if (!string.Equals(quiz.Status, QuizStatusNames.Draft, StringComparison.Ordinal))
            {
                return Task.FromResult(TeacherMutationUiResult.Locked(
                    "Published quizzes and their answer keys are permanently locked."));
            }

            if (stem.Length < 1 || optA.Length < 1 || optB.Length < 1 || optC.Length < 1 || optD.Length < 1)
            {
                return Task.FromResult(TeacherMutationUiResult.Validation(
                    "Enter a question prompt and fill in all four options (A to D)."));
            }

            if (correct is not ("A" or "B" or "C" or "D"))
            {
                return Task.FromResult(TeacherMutationUiResult.Validation(
                    "Select exactly one correct answer (A, B, C, or D)."));
            }

            // Reset existing correct flags first to preserve single-correct-key invariant during switch
            foreach (var existing in question.Choices)
            {
                existing.IsCorrect = false;
            }

            var optionMap = new Dictionary<string, string>(StringComparer.Ordinal)
            {
                ["A"] = optA,
                ["B"] = optB,
                ["C"] = optC,
                ["D"] = optD
            };

            question.Stem = stem;

            foreach (var label in new[] { "A", "B", "C", "D" })
            {
                var choice = question.Choices.FirstOrDefault(c =>
                    string.Equals(c.Label, label, StringComparison.OrdinalIgnoreCase));
                if (choice is null)
                {
                    choice = new ChoiceRecord
                    {
                        ChoiceId = AllocateChoiceId(),
                        Label = label,
                        ChoiceText = optionMap[label],
                        IsCorrect = false
                    };
                    question.Choices.Add(choice);
                }
                else
                {
                    choice.ChoiceText = optionMap[label];
                }
            }

            var newCorrectChoice = question.Choices.Single(c =>
                string.Equals(c.Label, correct, StringComparison.OrdinalIgnoreCase));
            newCorrectChoice.IsCorrect = true;

            quiz.UpdatedAtUtc = DateTimeOffset.UtcNow;
            return Task.FromResult(TeacherMutationUiResult.Success(question.QuestionId));
        }
    }

    public Task<TeacherClassResultsData?> GetTeacherClassResultsAsync(
        int teacherId,
        int? quizId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var ownedPublished = _quizzes
                .Where(q => q.TeacherId == teacherId && string.Equals(q.Status, QuizStatusNames.Published, StringComparison.Ordinal))
                .OrderByDescending(q => q.PublishedAtUtc ?? q.UpdatedAtUtc)
                .ThenByDescending(q => q.QuizId)
                .ToList();

            QuizRecord? selectedQuiz = null;
            if (quizId.HasValue)
            {
                selectedQuiz = ownedPublished.FirstOrDefault(q => q.QuizId == quizId.Value);
                if (selectedQuiz is null)
                {
                    return Task.FromResult<TeacherClassResultsData?>(null);
                }
            }

            var allowedQuizIds = selectedQuiz is not null
                ? new HashSet<int>([selectedQuiz.QuizId])
                : ownedPublished.Select(q => q.QuizId).ToHashSet();

            var quizTitles = ownedPublished.ToDictionary(q => q.QuizId, q => q.Title);

            var rows = _attempts
                .Where(a => allowedQuizIds.Contains(a.QuizId)
                    && string.Equals(a.Status, AttemptStatusNames.Graded, StringComparison.Ordinal)
                    && a.CorrectCount.HasValue
                    && a.TotalCount.HasValue
                    && a.ScorePct.HasValue
                    && a.GradedAtUtc.HasValue)
                .OrderByDescending(a => a.GradedAtUtc!.Value)
                .ThenByDescending(a => a.AttemptId)
                .Select(a => new TeacherClassAttemptRow(
                    a.AttemptId,
                    a.QuizId,
                    quizTitles[a.QuizId],
                    a.StudentUsername,
                    a.StudentFullName,
                    a.CorrectCount!.Value,
                    a.TotalCount!.Value,
                    a.ScorePct!.Value,
                    a.GradedAtUtc!.Value))
                .ToList();

            decimal? averageScore = rows.Count > 0
                ? Math.Round(rows.Average(r => r.ScorePct), 2, MidpointRounding.AwayFromZero)
                : null;

            var options = ownedPublished
                .Select(q => new TeacherPublishedQuizOption(q.QuizId, q.Title))
                .ToList();

            var data = new TeacherClassResultsData(
                selectedQuiz?.QuizId,
                selectedQuiz?.Title,
                options,
                rows,
                averageScore);

            return Task.FromResult<TeacherClassResultsData?>(data);
        }
    }

    public Task<IReadOnlyList<StudentQuizCatalogItem>> GetPublishedCatalogAsync(
        int studentId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var activeQuizIds = _attempts
                .Where(a => a.StudentId == studentId && a.Status == AttemptStatusNames.InProgress)
                .Select(a => a.QuizId)
                .ToHashSet();

            IReadOnlyList<StudentQuizCatalogItem> items = _quizzes
                .Where(q => string.Equals(q.Status, QuizStatusNames.Published, StringComparison.Ordinal))
                .OrderByDescending(q => q.PublishedAtUtc ?? q.UpdatedAtUtc)
                .ThenByDescending(q => q.QuizId)
                .Select(q => new StudentQuizCatalogItem(
                    q.QuizId,
                    q.Title,
                    q.Questions.Count,
                    q.PublishedAtUtc,
                    activeQuizIds.Contains(q.QuizId)))
                .ToList();

            return Task.FromResult(items);
        }
    }

    public Task<StudentQuizDetail?> GetPublishedQuizDetailAsync(
        int studentId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var quiz = _quizzes.FirstOrDefault(q =>
                q.QuizId == quizId && string.Equals(q.Status, QuizStatusNames.Published, StringComparison.Ordinal));
            if (quiz is null)
            {
                return Task.FromResult<StudentQuizDetail?>(null);
            }

            var activeAttempt = _attempts
                .Where(a => a.QuizId == quiz.QuizId
                    && a.StudentId == studentId
                    && a.Status == AttemptStatusNames.InProgress)
                .OrderByDescending(a => a.AttemptId)
                .FirstOrDefault();

            var detail = new StudentQuizDetail(
                quiz.QuizId,
                quiz.Title,
                quiz.Questions.Count,
                quiz.PublishedAtUtc,
                activeAttempt is not null,
                activeAttempt?.AttemptId);

            return Task.FromResult<StudentQuizDetail?>(detail);
        }
    }

    public Task<StudentTakeSession?> GetTakeSessionAsync(
        int studentId,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var quiz = _quizzes.FirstOrDefault(q =>
                q.QuizId == quizId && string.Equals(q.Status, QuizStatusNames.Published, StringComparison.Ordinal));
            if (quiz is null)
            {
                return Task.FromResult<StudentTakeSession?>(null);
            }

            var activeAttempt = _attempts
                .Where(a => a.QuizId == quiz.QuizId
                    && a.StudentId == studentId
                    && a.Status == AttemptStatusNames.InProgress)
                .OrderByDescending(a => a.AttemptId)
                .FirstOrDefault();

            var questions = quiz.Questions
                .OrderBy(q => q.QuestionNo)
                .ThenBy(q => q.QuestionId)
                .Select(q => new StudentQuestionItem(
                    q.QuestionId,
                    q.QuestionNo,
                    q.Stem,
                    q.Choices
                        .OrderBy(c => c.Label, StringComparer.Ordinal)
                        .Select(c => new StudentChoiceItem(c.ChoiceId, c.Label, c.ChoiceText))
                        .ToList()))
                .ToList();

            var savedAnswers = activeAttempt is null
                ? new Dictionary<int, int>()
                : new Dictionary<int, int>(activeAttempt.SelectedChoicesByQuestionId);

            var session = new StudentTakeSession(
                quiz.QuizId,
                quiz.Title,
                activeAttempt?.AttemptId,
                activeAttempt?.Status,
                questions,
                savedAnswers);

            return Task.FromResult<StudentTakeSession?>(session);
        }
    }

    public Task<StartAttemptUiResult> StartOrResumeAttemptAsync(
        int studentId,
        string studentUsername,
        string studentFullName,
        int quizId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var quiz = _quizzes.FirstOrDefault(q =>
                q.QuizId == quizId && string.Equals(q.Status, QuizStatusNames.Published, StringComparison.Ordinal));
            if (quiz is null)
            {
                return Task.FromResult(StartAttemptUiResult.NotFound());
            }

            var existing = _attempts
                .Where(a => a.QuizId == quiz.QuizId
                    && a.StudentId == studentId
                    && a.Status == AttemptStatusNames.InProgress)
                .OrderByDescending(a => a.AttemptId)
                .FirstOrDefault();

            if (existing is not null)
            {
                return Task.FromResult(StartAttemptUiResult.Success(existing.AttemptId));
            }

            var attempt = new AttemptRecord
            {
                AttemptId = AllocateAttemptId(),
                QuizId = quiz.QuizId,
                StudentId = studentId,
                StudentUsername = studentUsername,
                StudentFullName = studentFullName,
                Status = AttemptStatusNames.InProgress,
                StartedAtUtc = DateTimeOffset.UtcNow
            };

            _attempts.Add(attempt);
            return Task.FromResult(StartAttemptUiResult.Success(attempt.AttemptId));
        }
    }

    public Task<SubmitAttemptUiResult> SubmitAttemptAsync(
        int studentId,
        int quizId,
        int attemptId,
        IReadOnlyDictionary<int, int> selectedChoicesByQuestionId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var quiz = _quizzes.FirstOrDefault(q =>
                q.QuizId == quizId && string.Equals(q.Status, QuizStatusNames.Published, StringComparison.Ordinal));
            if (quiz is null)
            {
                return Task.FromResult(SubmitAttemptUiResult.NotFound());
            }

            var attempt = _attempts.FirstOrDefault(a =>
                a.AttemptId == attemptId && a.QuizId == quizId && a.StudentId == studentId);
            if (attempt is null)
            {
                return Task.FromResult(SubmitAttemptUiResult.NotFound());
            }

            if (!string.Equals(attempt.Status, AttemptStatusNames.InProgress, StringComparison.Ordinal))
            {
                return Task.FromResult(SubmitAttemptUiResult.Conflict(
                    "This attempt has already been submitted.",
                    attempt.AttemptId));
            }

            var questionsById = quiz.Questions.ToDictionary(q => q.QuestionId);
            var validatedAnswers = new Dictionary<int, int>();

            foreach (var (questionId, choiceId) in selectedChoicesByQuestionId)
            {
                if (!questionsById.TryGetValue(questionId, out var question))
                {
                    return Task.FromResult(SubmitAttemptUiResult.Validation(
                        "One or more submitted answers do not belong to this quiz."));
                }

                var matchingChoice = question.Choices.FirstOrDefault(c => c.ChoiceId == choiceId);
                if (matchingChoice is null)
                {
                    return Task.FromResult(SubmitAttemptUiResult.Validation(
                        "One or more selected choices are invalid for the submitted question."));
                }

                validatedAnswers[questionId] = choiceId;
            }

            // Atomic in-memory transition: In Progress -> Submitted
            attempt.SelectedChoicesByQuestionId.Clear();
            foreach (var (questionId, choiceId) in validatedAnswers)
            {
                attempt.SelectedChoicesByQuestionId[questionId] = choiceId;
            }

            attempt.SubmittedAtUtc = DateTimeOffset.UtcNow;
            attempt.Status = AttemptStatusNames.Submitted;

            return Task.FromResult(SubmitAttemptUiResult.Success(attempt.AttemptId));
        }
    }

    public Task<StudentSubmissionConfirmation?> GetSubmittedConfirmationAsync(
        int studentId,
        int attemptId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var attempt = _attempts.FirstOrDefault(a =>
                a.AttemptId == attemptId
                && a.StudentId == studentId
                && a.Status == AttemptStatusNames.Submitted);
            if (attempt is null || !attempt.SubmittedAtUtc.HasValue)
            {
                return Task.FromResult<StudentSubmissionConfirmation?>(null);
            }

            var quiz = _quizzes.FirstOrDefault(q => q.QuizId == attempt.QuizId);
            if (quiz is null)
            {
                return Task.FromResult<StudentSubmissionConfirmation?>(null);
            }

            return Task.FromResult<StudentSubmissionConfirmation?>(new StudentSubmissionConfirmation(
                attempt.AttemptId,
                quiz.QuizId,
                quiz.Title,
                attempt.Status,
                attempt.SelectedChoicesByQuestionId.Count,
                quiz.Questions.Count,
                attempt.SubmittedAtUtc.Value));
        }
    }

    public Task<GradeAttemptUiResult> GradeSubmittedAttemptAsync(
        int studentId,
        int attemptId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var attempt = _attempts.FirstOrDefault(a => a.AttemptId == attemptId && a.StudentId == studentId);
            if (attempt is null)
            {
                return Task.FromResult(GradeAttemptUiResult.NotFound());
            }

            // Idempotent & immutable: never re-grade an already Graded attempt
            if (string.Equals(attempt.Status, AttemptStatusNames.Graded, StringComparison.Ordinal))
            {
                return Task.FromResult(GradeAttemptUiResult.Success(attempt.AttemptId));
            }

            // One-way transition guard: only Submitted attempts can be graded
            if (!string.Equals(attempt.Status, AttemptStatusNames.Submitted, StringComparison.Ordinal))
            {
                return Task.FromResult(GradeAttemptUiResult.Conflict(
                    "Only submitted attempts can be graded."));
            }

            var quiz = _quizzes.FirstOrDefault(q =>
                q.QuizId == attempt.QuizId && string.Equals(q.Status, QuizStatusNames.Published, StringComparison.Ordinal));
            if (quiz is null || quiz.Questions.Count == 0)
            {
                return Task.FromResult(GradeAttemptUiResult.Conflict(
                    "Unable to grade this attempt because the quiz has no locked questions."));
            }

            var totalCount = quiz.Questions.Count;
            var correctCount = 0;

            foreach (var question in quiz.Questions)
            {
                if (attempt.SelectedChoicesByQuestionId.TryGetValue(question.QuestionId, out var selectedChoiceId))
                {
                    var isCorrect = question.Choices.Any(c => c.ChoiceId == selectedChoiceId && c.IsCorrect);
                    if (isCorrect)
                    {
                        correctCount++;
                    }
                }
            }

            var scorePct = Math.Round(correctCount * 100m / totalCount, 2, MidpointRounding.AwayFromZero);

            attempt.CorrectCount = correctCount;
            attempt.TotalCount = totalCount;
            attempt.ScorePct = scorePct;
            attempt.GradedAtUtc = DateTimeOffset.UtcNow;
            attempt.Status = AttemptStatusNames.Graded;

            return Task.FromResult(GradeAttemptUiResult.Success(attempt.AttemptId));
        }
    }

    public Task<StudentAttemptResultItem?> GetStudentAttemptResultAsync(
        int studentId,
        int attemptId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var attempt = _attempts.FirstOrDefault(a =>
                a.AttemptId == attemptId
                && a.StudentId == studentId
                && string.Equals(a.Status, AttemptStatusNames.Graded, StringComparison.Ordinal));

            if (attempt is null
                || !attempt.CorrectCount.HasValue
                || !attempt.TotalCount.HasValue
                || !attempt.ScorePct.HasValue
                || !attempt.GradedAtUtc.HasValue)
            {
                return Task.FromResult<StudentAttemptResultItem?>(null);
            }

            var quiz = _quizzes.FirstOrDefault(q => q.QuizId == attempt.QuizId);
            if (quiz is null)
            {
                return Task.FromResult<StudentAttemptResultItem?>(null);
            }

            return Task.FromResult<StudentAttemptResultItem?>(new StudentAttemptResultItem(
                attempt.AttemptId,
                quiz.QuizId,
                quiz.Title,
                attempt.Status,
                attempt.CorrectCount.Value,
                attempt.TotalCount.Value,
                attempt.ScorePct.Value,
                attempt.SubmittedAtUtc,
                attempt.GradedAtUtc.Value));
        }
    }

    public Task<IReadOnlyList<StudentAttemptResultItem>> GetStudentAttemptHistoryAsync(
        int studentId,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        lock (_sync)
        {
            var quizTitles = _quizzes.ToDictionary(q => q.QuizId, q => q.Title);

            IReadOnlyList<StudentAttemptResultItem> items = _attempts
                .Where(a => a.StudentId == studentId
                    && string.Equals(a.Status, AttemptStatusNames.Graded, StringComparison.Ordinal)
                    && a.CorrectCount.HasValue
                    && a.TotalCount.HasValue
                    && a.ScorePct.HasValue
                    && a.GradedAtUtc.HasValue)
                .OrderByDescending(a => a.GradedAtUtc!.Value)
                .ThenByDescending(a => a.AttemptId)
                .Select(a => new StudentAttemptResultItem(
                    a.AttemptId,
                    a.QuizId,
                    quizTitles.TryGetValue(a.QuizId, out var title) ? title : "Quiz",
                    a.Status,
                    a.CorrectCount!.Value,
                    a.TotalCount!.Value,
                    a.ScorePct!.Value,
                    a.SubmittedAtUtc,
                    a.GradedAtUtc!.Value))
                .ToList();

            return Task.FromResult(items);
        }
    }

    private static TeacherQuizDetail MapTeacherQuizDetail(QuizRecord quiz)
    {
        var questions = quiz.Questions
            .OrderBy(q => q.QuestionNo)
            .ThenBy(q => q.QuestionId)
            .Select(q => new TeacherQuestionItem(
                q.QuestionId,
                q.QuestionNo,
                q.Stem,
                q.Choices
                    .OrderBy(c => c.Label, StringComparer.Ordinal)
                    .Select(c => new TeacherChoiceItem(c.ChoiceId, c.Label, c.ChoiceText, c.IsCorrect))
                    .ToList()))
            .ToList();

        return new TeacherQuizDetail(
            quiz.QuizId,
            quiz.Title,
            quiz.Status,
            quiz.CreatedAtUtc,
            quiz.UpdatedAtUtc,
            quiz.PublishedAtUtc,
            questions);
    }

    private static List<string> EvaluatePublishIssues(QuizRecord quiz)
    {
        var issues = new List<string>();
        if (quiz.Questions.Count == 0)
        {
            issues.Add("Add at least one complete question before publishing.");
            return issues;
        }

        var requiredLabels = new HashSet<string>(["A", "B", "C", "D"], StringComparer.Ordinal);
        foreach (var question in quiz.Questions.OrderBy(q => q.QuestionNo).ThenBy(q => q.QuestionId))
        {
            var labels = question.Choices
                .Select(c => c.Label.Trim().ToUpperInvariant())
                .ToHashSet(StringComparer.Ordinal);
            var hasValidStem = !string.IsNullOrWhiteSpace(question.Stem);
            var hasFourChoices = question.Choices.Count == 4 && labels.SetEquals(requiredLabels);
            var allNonEmpty = question.Choices.All(c => !string.IsNullOrWhiteSpace(c.ChoiceText));
            var correctCount = question.Choices.Count(c => c.IsCorrect);

            if (!hasValidStem || !hasFourChoices || !allNonEmpty || correctCount != 1)
            {
                issues.Add($"Complete question {question.QuestionNo}: ensure a prompt, four non-empty options (A–D), and exactly one correct answer.");
            }
        }

        return issues;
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
