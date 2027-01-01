using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Contracts.Student;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Repositories;

namespace OnlineQuiz.Infrastructure.Persistence.Seed;

public sealed record DemoWorkflowSeedSummary(
    int UsersCount,
    int QuizzesCount,
    int QuestionsCount,
    int ChoicesCount,
    int AttemptsCount,
    int AnswersCount,
    bool SeededFresh);

public sealed class DatabaseSeeder
{
    private readonly QuizDbContext _dbContext;
    private readonly IPasswordHasher _passwordHasher;

    public DatabaseSeeder(QuizDbContext dbContext, IPasswordHasher passwordHasher)
    {
        _dbContext = dbContext;
        _passwordHasher = passwordHasher;
    }

    public async Task<int> SeedUsersAsync(string demoPassword, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(demoPassword))
        {
            throw new ArgumentException("A seed password is required.", nameof(demoPassword));
        }

        var created = 0;

        foreach (var account in SeedAccounts.Default)
        {
            var exists = await _dbContext.Users
                .AnyAsync(user => user.Username == account.Username, cancellationToken);
            if (exists)
            {
                continue;
            }

            var passwordHash = _passwordHasher.HashPassword(account.Username, demoPassword);
            _dbContext.Users.Add(new User(account.Username, account.FullName, account.Role, passwordHash));
            created++;
        }

        if (created > 0)
        {
            try
            {
                await _dbContext.SaveChangesAsync(cancellationToken);
            }
            catch (DbUpdateException exception) when (IsUniqueUsernameConflict(exception))
            {
                foreach (var entry in _dbContext.ChangeTracker
                             .Entries<User>()
                             .Where(entry => entry.State == EntityState.Added))
                {
                    entry.State = EntityState.Detached;
                }

                created = 0;
            }
        }

        return created;
    }

    public async Task<DemoWorkflowSeedSummary> SeedDemoWorkflowAsync(
        string demoPassword,
        CancellationToken cancellationToken = default)
    {
        await SeedUsersAsync(demoPassword, cancellationToken);

        var teacher = await _dbContext.Users
            .SingleAsync(user => user.Username == "teacher1", cancellationToken);
        var student1 = await _dbContext.Users
            .SingleAsync(user => user.Username == "student1", cancellationToken);
        var student2 = await _dbContext.Users
            .SingleAsync(user => user.Username == "student2", cancellationToken);

        var alreadySeeded = await _dbContext.Quizzes
            .AsNoTracking()
            .AnyAsync(quiz => quiz.TeacherId == teacher.UserId && quiz.Title == "Week 1 Math Quiz", cancellationToken);

        if (alreadySeeded)
        {
            return await ReadWorkflowCountsAsync(seededFresh: false, cancellationToken);
        }

        var baselineTime = new DateTime(2026, 12, 27, 8, 0, 0, DateTimeKind.Utc);

        var mathQuiz = Quiz.CreateDraft(teacher.UserId, "Week 1 Math Quiz", baselineTime);
        var incompleteDraft = Quiz.CreateDraft(teacher.UserId, "Q", baselineTime.AddMinutes(5));
        _dbContext.Quizzes.AddRange(mathQuiz, incompleteDraft);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var questionRepo = new EfQuestionChoiceRepository(_dbContext);
        var mathSpecs = new[]
        {
            (No: 1, Stem: "Solve for x: 2x + 5 = 13.", A: "3", B: "4", C: "6", D: "9", Key: ChoiceLabel.B),
            (No: 2, Stem: "What is the slope of y = 3x - 2?", A: "-2", B: "-3", C: "2", D: "3", Key: ChoiceLabel.D),
            (No: 3, Stem: "Simplify 3(x + 2) - x.", A: "2x + 6", B: "2x + 2", C: "3x + 6", D: "4x + 6", Key: ChoiceLabel.A),
            (No: 4, Stem: "Which expression is equivalent to x^2 - 9?", A: "(x - 9)(x + 1)", B: "(x - 3)^2", C: "(x - 3)(x + 3)", D: "(x + 3)^2", Key: ChoiceLabel.C),
            (No: 5, Stem: "What is the y-intercept of y = -2x + 7?", A: "-2", B: "2", C: "5", D: "7", Key: ChoiceLabel.D)
        };

        var mathQuestions = new List<Question>(mathSpecs.Length);
        foreach (var spec in mathSpecs)
        {
            var savedQuestion = await questionRepo.AddQuestionWithChoicesAsync(
                teacher.UserId,
                Question.CreateWithFourChoices(
                    mathQuiz.QuizId,
                    spec.No,
                    spec.Stem,
                    [
                        Choice.Create(ChoiceLabel.A, spec.A, spec.Key == ChoiceLabel.A),
                        Choice.Create(ChoiceLabel.B, spec.B, spec.Key == ChoiceLabel.B),
                        Choice.Create(ChoiceLabel.C, spec.C, spec.Key == ChoiceLabel.C),
                        Choice.Create(ChoiceLabel.D, spec.D, spec.Key == ChoiceLabel.D)
                    ]),
                cancellationToken);
            mathQuestions.Add(savedQuestion);
        }

        // Report fixture Quiz 2 ("Q"): Draft with 1 question and 3 choices (incomplete publish fixture)
        var partialQuestion = Question.Create(incompleteDraft.QuizId, 1, "Which organelle produces most ATP in a eukaryotic cell?");
        partialQuestion.AddChoice(Choice.Create(ChoiceLabel.A, "Nucleus", isCorrect: false));
        partialQuestion.AddChoice(Choice.Create(ChoiceLabel.B, "Mitochondrion", isCorrect: true));
        partialQuestion.AddChoice(Choice.Create(ChoiceLabel.C, "Golgi apparatus", isCorrect: false));
        _dbContext.Questions.Add(partialQuestion);
        await _dbContext.SaveChangesAsync(cancellationToken);

        var publishService = new EfQuizPublishPersistence(_dbContext);
        var publishResult = await publishService.PublishOwnedDraftAsync(
            teacher.UserId,
            mathQuiz.QuizId,
            baselineTime.AddMinutes(30),
            cancellationToken);
        if (!publishResult.Succeeded)
        {
            throw new InvalidOperationException($"Failed to publish demo quiz: {publishResult.ErrorMessage}");
        }

        var attemptRepo = new EfAttemptPersistenceRepository(_dbContext);
        var gradingRepo = new EfGradingPersistenceRepository(_dbContext);

        // student1 Attempt 1: 4/5 = 80.00%
        await SeedSingleGradedAttemptAsync(
            attemptRepo,
            gradingRepo,
            student1.UserId,
            mathQuiz.QuizId,
            mathQuestions,
            correctCount: 4,
            baselineTime.AddHours(1),
            cancellationToken);

        // student1 Attempt 2: 5/5 = 100.00%
        await SeedSingleGradedAttemptAsync(
            attemptRepo,
            gradingRepo,
            student1.UserId,
            mathQuiz.QuizId,
            mathQuestions,
            correctCount: 5,
            baselineTime.AddHours(2),
            cancellationToken);

        // student2 Attempt 1: 3/5 = 60.00%
        await SeedSingleGradedAttemptAsync(
            attemptRepo,
            gradingRepo,
            student2.UserId,
            mathQuiz.QuizId,
            mathQuestions,
            correctCount: 3,
            baselineTime.AddHours(3),
            cancellationToken);

        return await ReadWorkflowCountsAsync(seededFresh: true, cancellationToken);
    }

    private static async Task SeedSingleGradedAttemptAsync(
        EfAttemptPersistenceRepository attemptRepo,
        EfGradingPersistenceRepository gradingRepo,
        int studentId,
        int quizId,
        IReadOnlyList<Question> questions,
        int correctCount,
        DateTime timestampUtc,
        CancellationToken cancellationToken)
    {
        var started = await attemptRepo.StartAttemptAsync(studentId, quizId, timestampUtc.AddMinutes(-10), cancellationToken);
        if (!started.Succeeded || started.AttemptId is null)
        {
            throw new InvalidOperationException($"Failed to start demo attempt: {started.ErrorMessage}");
        }

        var selections = new List<SelectedAnswerInput>(questions.Count);
        for (var i = 0; i < questions.Count; i++)
        {
            var question = questions[i];
            var choice = i < correctCount
                ? question.Choices.Single(c => c.IsCorrect)
                : question.Choices.First(c => !c.IsCorrect);
            selections.Add(new SelectedAnswerInput(question.QuestionId, choice.ChoiceId));
        }

        var submitted = await attemptRepo.SubmitAnswersAtomicallyAsync(
            studentId,
            started.AttemptId.Value,
            selections,
            timestampUtc.AddSeconds(-5),
            cancellationToken);
        if (!submitted.Succeeded)
        {
            throw new InvalidOperationException($"Failed to submit demo attempt: {submitted.ErrorMessage}");
        }

        var graded = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(
            started.AttemptId.Value,
            timestampUtc,
            cancellationToken);
        if (!graded.Succeeded)
        {
            throw new InvalidOperationException($"Failed to grade demo attempt: {graded.ErrorMessage}");
        }
    }

    private async Task<DemoWorkflowSeedSummary> ReadWorkflowCountsAsync(
        bool seededFresh,
        CancellationToken cancellationToken)
    {
        var usersCount = await _dbContext.Users.CountAsync(cancellationToken);
        var quizzesCount = await _dbContext.Quizzes.CountAsync(cancellationToken);
        var questionsCount = await _dbContext.Questions.CountAsync(cancellationToken);
        var choicesCount = await _dbContext.Choices.CountAsync(cancellationToken);
        var attemptsCount = await _dbContext.Attempts.CountAsync(cancellationToken);
        var answersCount = await _dbContext.Answers.CountAsync(cancellationToken);

        return new DemoWorkflowSeedSummary(
            usersCount,
            quizzesCount,
            questionsCount,
            choicesCount,
            attemptsCount,
            answersCount,
            seededFresh);
    }

    private static bool IsUniqueUsernameConflict(DbUpdateException exception)
    {
        return exception.InnerException is SqliteException { SqliteErrorCode: 19 } sqliteException
            && sqliteException.Message.Contains("users.username", StringComparison.OrdinalIgnoreCase);
    }
}
