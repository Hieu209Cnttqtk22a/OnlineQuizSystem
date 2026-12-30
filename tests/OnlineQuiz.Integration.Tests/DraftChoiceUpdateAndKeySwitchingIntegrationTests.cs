using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Contracts.Teacher;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class DraftChoiceUpdateAndKeySwitchingIntegrationTests
{
    private static async Task<(User TeacherA, User TeacherB, User Student, Quiz DraftQuiz, Question Question1)>
        SeedDraftQuizWithQuestionAsync(SqliteTestDatabase database)
    {
        using var context = database.CreateContext();
        var hasher = new IdentityPasswordHasher();
        await new DatabaseSeeder(context, hasher).SeedUsersAsync("Demo@123");

        var teacherB = new User("teacher2", "Prof. Owen Grant", UserRole.Teacher, hasher.HashPassword("teacher2", "Demo@123"));
        context.Users.Add(teacherB);
        await context.SaveChangesAsync();

        var teacherA = await context.Users.SingleAsync(u => u.Username == "teacher1");
        var student = await context.Users.SingleAsync(u => u.Username == "student1");

        var quiz = Quiz.CreateDraft(teacherA.UserId, "Draft Algebra Quiz");
        context.Quizzes.Add(quiz);
        await context.SaveChangesAsync();

        var qRepo = new EfQuestionChoiceRepository(context);
        var q1 = await qRepo.AddQuestionWithChoicesAsync(
            teacherA.UserId,
            Question.CreateWithFourChoices(
                quiz.QuizId,
                1,
                "Original Stem: 2x = 6",
                [
                    Choice.Create(ChoiceLabel.A, "3", isCorrect: true),
                    Choice.Create(ChoiceLabel.B, "4", isCorrect: false),
                    Choice.Create(ChoiceLabel.C, "6", isCorrect: false),
                    Choice.Create(ChoiceLabel.D, "9", isCorrect: false)
                ]));

        return (teacherA, teacherB, student, quiz, q1);
    }

    [Fact]
    public async Task Q13_UpdateDraftStemChoicesAndSwitchKeyAtoC_PersistsAtomicallyAcrossFreshConnection()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, _, quiz, q1) = await SeedDraftQuizWithQuestionAsync(database);

        using (var context = database.CreateContext())
        {
            var repo = new EfDraftChoiceUpdateRepository(context);

            var switchResult = await repo.UpdateDraftQuestionChoicesAndKeyAsync(
                teacherA.UserId,
                new DraftQuestionUpdateRequest(
                    q1.QuestionId,
                    "  Revised Stem: 3x = 18  ",
                    [
                        new DraftChoiceUpdateInput(ChoiceLabel.A, "2"),
                        new DraftChoiceUpdateInput(ChoiceLabel.B, "4"),
                        new DraftChoiceUpdateInput(ChoiceLabel.C, "6"),
                        new DraftChoiceUpdateInput(ChoiceLabel.D, "8")
                    ],
                    ChoiceLabel.C));

            Assert.True(switchResult.Succeeded);
            Assert.Equal(DraftChoiceUpdateStatus.Updated, switchResult.Status);
            Assert.Equal(q1.QuestionId, switchResult.QuestionId);
            Assert.Equal(ChoiceLabel.C, switchResult.CorrectLabel);

            // Switch key a second time (C -> D) without changing stem
            var secondSwitch = await repo.UpdateDraftQuestionChoicesAndKeyAsync(
                teacherA.UserId,
                new DraftQuestionUpdateRequest(
                    q1.QuestionId,
                    null,
                    [
                        new DraftChoiceUpdateInput(ChoiceLabel.A, "2"),
                        new DraftChoiceUpdateInput(ChoiceLabel.B, "4"),
                        new DraftChoiceUpdateInput(ChoiceLabel.C, "5"),
                        new DraftChoiceUpdateInput(ChoiceLabel.D, "6")
                    ],
                    ChoiceLabel.D));

            Assert.True(secondSwitch.Succeeded);
            Assert.Equal(ChoiceLabel.D, secondSwitch.CorrectLabel);
        }

        SqliteConnection.ClearAllPools();

        using var freshContext = database.CreateContext();
        var reloaded = await freshContext.Questions
            .AsNoTracking()
            .Include(q => q.Choices.OrderBy(c => c.Label))
            .SingleAsync(q => q.QuestionId == q1.QuestionId);

        Assert.Equal("Revised Stem: 3x = 18", reloaded.Stem);
        Assert.Equal(4, reloaded.Choices.Count);
        Assert.Equal("5", reloaded.Choices.Single(c => c.Label == ChoiceLabel.C).ChoiceText);
        Assert.Equal("6", reloaded.Choices.Single(c => c.Label == ChoiceLabel.D).ChoiceText);
        var singleKey = Assert.Single(reloaded.Choices, c => c.IsCorrect);
        Assert.Equal(ChoiceLabel.D, singleKey.Label);
        Assert.Equal(1, await freshContext.Choices.CountAsync(c => c.QuestionId == q1.QuestionId && c.IsCorrect));
    }

    [Fact]
    public async Task AtomicRollback_WhenChoiceUpdateFailsMidTransaction_PreservesOldStemTextsAndOriginalKey()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, _, _, q1) = await SeedDraftQuizWithQuestionAsync(database);

        using (var setupContext = database.CreateContext())
        {
            // Abort AFTER stem update and old-key reset (is_correct=0) have already executed in the transaction
            await setupContext.Database.ExecuteSqlRawAsync(
                """
                CREATE TRIGGER trg_test_fail_on_sentinel_choice
                BEFORE UPDATE ON choices
                FOR EACH ROW
                WHEN NEW.choice_text = 'SIMULATE_ROLLBACK_CHOICE'
                BEGIN
                    SELECT RAISE(ABORT, 'SIMULATED_KEY_SWITCH_FAILURE');
                END;
                """);
        }

        using (var context = database.CreateContext())
        {
            var repo = new EfDraftChoiceUpdateRepository(context);

            var ex = await Assert.ThrowsAsync<SqliteException>(() =>
                repo.UpdateDraftQuestionChoicesAndKeyAsync(
                    teacherA.UserId,
                    new DraftQuestionUpdateRequest(
                        q1.QuestionId,
                        "Should Roll Back Stem",
                        [
                            new DraftChoiceUpdateInput(ChoiceLabel.A, "New A"),
                            new DraftChoiceUpdateInput(ChoiceLabel.B, "New B"),
                            new DraftChoiceUpdateInput(ChoiceLabel.C, "SIMULATE_ROLLBACK_CHOICE"),
                            new DraftChoiceUpdateInput(ChoiceLabel.D, "New D")
                        ],
                        ChoiceLabel.C)));

            Assert.Contains("SIMULATED_KEY_SWITCH_FAILURE", ex.Message, StringComparison.Ordinal);
        }

        SqliteConnection.ClearAllPools();

        using var verifyContext = database.CreateContext();
        var reloaded = await verifyContext.Questions
            .AsNoTracking()
            .Include(q => q.Choices.OrderBy(c => c.Label))
            .SingleAsync(q => q.QuestionId == q1.QuestionId);

        Assert.Equal("Original Stem: 2x = 6", reloaded.Stem);
        Assert.Equal("3", reloaded.Choices.Single(c => c.Label == ChoiceLabel.A).ChoiceText);
        Assert.Equal("6", reloaded.Choices.Single(c => c.Label == ChoiceLabel.C).ChoiceText);
        var preservedKey = Assert.Single(reloaded.Choices, c => c.IsCorrect);
        Assert.Equal(ChoiceLabel.A, preservedKey.Label);
    }

    [Fact]
    public async Task Q18_Q19_PublishedQuizUpdate_BlockedByRepositoryAndDatabaseLockTriggers()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, _, quiz, q1) = await SeedDraftQuizWithQuestionAsync(database);

        using (var context = database.CreateContext())
        {
            var publisher = new EfQuizPublishPersistence(context);
            Assert.True((await publisher.PublishOwnedDraftAsync(teacherA.UserId, quiz.QuizId)).Succeeded);

            var repo = new EfDraftChoiceUpdateRepository(context);
            var lockedResult = await repo.UpdateDraftQuestionChoicesAndKeyAsync(
                teacherA.UserId,
                new DraftQuestionUpdateRequest(
                    q1.QuestionId,
                    "Post-Publish Tamper",
                    [
                        new DraftChoiceUpdateInput(ChoiceLabel.A, "X"),
                        new DraftChoiceUpdateInput(ChoiceLabel.B, "Y"),
                        new DraftChoiceUpdateInput(ChoiceLabel.C, "Z"),
                        new DraftChoiceUpdateInput(ChoiceLabel.D, "W")
                    ],
                    ChoiceLabel.C));

            Assert.Equal(DraftChoiceUpdateStatus.QuizPublishedLocked, lockedResult.Status);
            Assert.False(lockedResult.Succeeded);

            // Q18 & Q19 DB lock triggers also enforce LOCK_VIOLATION directly
            var q18Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE questions SET stem = {"Raw Tamper"} WHERE question_id = {q1.QuestionId};"));
            Assert.Contains("LOCK_VIOLATION", q18Ex.Message, StringComparison.Ordinal);

            var q19Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE choices SET is_correct = {0} WHERE question_id = {q1.QuestionId} AND label = {"A"};"));
            Assert.Contains("LOCK_VIOLATION", q19Ex.Message, StringComparison.Ordinal);
        }

        using var verifyContext = database.CreateContext();
        var reloaded = await verifyContext.Questions
            .AsNoTracking()
            .Include(q => q.Choices)
            .SingleAsync(q => q.QuestionId == q1.QuestionId);
        Assert.Equal("Original Stem: 2x = 6", reloaded.Stem);
        Assert.Equal(ChoiceLabel.A, reloaded.Choices.Single(c => c.IsCorrect).Label);
    }

    [Fact]
    public async Task CrossTeacherStudentAndInvalidInputs_AreDeniedWithZeroMutations()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, teacherB, student, _, q1) = await SeedDraftQuizWithQuestionAsync(database);

        using var context = database.CreateContext();
        var repo = new EfDraftChoiceUpdateRepository(context);

        var validRequest = new DraftQuestionUpdateRequest(
            q1.QuestionId,
            "Unauthorized Edit",
            [
                new DraftChoiceUpdateInput(ChoiceLabel.A, "1"),
                new DraftChoiceUpdateInput(ChoiceLabel.B, "2"),
                new DraftChoiceUpdateInput(ChoiceLabel.C, "3"),
                new DraftChoiceUpdateInput(ChoiceLabel.D, "4")
            ],
            ChoiceLabel.B);

        Assert.Equal(DraftChoiceUpdateStatus.Forbidden, (await repo.UpdateDraftQuestionChoicesAndKeyAsync(teacherB.UserId, validRequest)).Status);
        Assert.Equal(DraftChoiceUpdateStatus.Forbidden, (await repo.UpdateDraftQuestionChoicesAndKeyAsync(student.UserId, validRequest)).Status);
        Assert.Equal(DraftChoiceUpdateStatus.NotFound, (await repo.UpdateDraftQuestionChoicesAndKeyAsync(teacherA.UserId, validRequest with { QuestionId = 99999 })).Status);

        // Blank stem, blank choice text, duplicate label, invalid correct label
        Assert.Equal(DraftChoiceUpdateStatus.InvalidInput, (await repo.UpdateDraftQuestionChoicesAndKeyAsync(teacherA.UserId, validRequest with { UpdatedStem = "   " })).Status);
        Assert.Equal(
            DraftChoiceUpdateStatus.InvalidInput,
            (await repo.UpdateDraftQuestionChoicesAndKeyAsync(
                teacherA.UserId,
                validRequest with
                {
                    Choices =
                    [
                        new DraftChoiceUpdateInput(ChoiceLabel.A, "   "),
                        new DraftChoiceUpdateInput(ChoiceLabel.B, "2"),
                        new DraftChoiceUpdateInput(ChoiceLabel.C, "3"),
                        new DraftChoiceUpdateInput(ChoiceLabel.D, "4")
                    ]
                })).Status);
        Assert.Equal(
            DraftChoiceUpdateStatus.InvalidInput,
            (await repo.UpdateDraftQuestionChoicesAndKeyAsync(
                teacherA.UserId,
                validRequest with
                {
                    Choices =
                    [
                        new DraftChoiceUpdateInput(ChoiceLabel.A, "1"),
                        new DraftChoiceUpdateInput(ChoiceLabel.A, "2"),
                        new DraftChoiceUpdateInput(ChoiceLabel.C, "3"),
                        new DraftChoiceUpdateInput(ChoiceLabel.D, "4")
                    ]
                })).Status);
        Assert.Equal(
            DraftChoiceUpdateStatus.InvalidInput,
            (await repo.UpdateDraftQuestionChoicesAndKeyAsync(teacherA.UserId, validRequest with { CorrectLabel = (ChoiceLabel)99 })).Status);

        var unchanged = await context.Questions.AsNoTracking().Include(q => q.Choices).SingleAsync(q => q.QuestionId == q1.QuestionId);
        Assert.Equal("Original Stem: 2x = 6", unchanged.Stem);
        Assert.Equal(ChoiceLabel.A, unchanged.Choices.Single(c => c.IsCorrect).Label);
    }
}
