using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class McqTransactionAndSingleKeyVerificationTests
{
    private static async Task<(User Teacher, Quiz DraftQuiz)> SeedTeacherAndDraftQuizAsync(
        SqliteTestDatabase database,
        string title = "Week 1 Math Quiz")
    {
        using var context = database.CreateContext();
        await new DatabaseSeeder(context, new IdentityPasswordHasher()).SeedUsersAsync("Demo@123");
        var teacher = await context.Users.SingleAsync(u => u.Username == "teacher1");

        var quiz = Quiz.CreateDraft(teacher.UserId, title);
        context.Quizzes.Add(quiz);
        await context.SaveChangesAsync();

        return (teacher, quiz);
    }

    private static Question BuildCompleteQuestion(
        int quizId,
        int questionNo,
        string stem,
        string a,
        string b,
        string c,
        string d,
        ChoiceLabel correctLabel)
        => Question.CreateWithFourChoices(
            quizId,
            questionNo,
            stem,
            [
                Choice.Create(ChoiceLabel.A, a, correctLabel == ChoiceLabel.A),
                Choice.Create(ChoiceLabel.B, b, correctLabel == ChoiceLabel.B),
                Choice.Create(ChoiceLabel.C, c, correctLabel == ChoiceLabel.C),
                Choice.Create(ChoiceLabel.D, d, correctLabel == ChoiceLabel.D)
            ]);

    [Fact]
    public async Task Q11_FiveMcqsTwentyChoicesFiveKeys_PersistedAtomicallyAndReloadedOnFreshConnection()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, quiz) = await SeedTeacherAndDraftQuizAsync(database);

        var demoQuestions = new[]
        {
            (No: 1, Stem: "Solve for x: 2x + 5 = 13.", A: "3", B: "4", C: "6", D: "9", Key: ChoiceLabel.B),
            (No: 2, Stem: "What is the slope of y = 3x - 2?", A: "-2", B: "-3", C: "2", D: "3", Key: ChoiceLabel.D),
            (No: 3, Stem: "Simplify 3(x + 2) - x.", A: "2x + 6", B: "2x + 2", C: "3x + 6", D: "4x + 6", Key: ChoiceLabel.A),
            (No: 4, Stem: "Which expression is equivalent to x^2 - 9?", A: "(x - 9)(x + 1)", B: "(x - 3)^2", C: "(x - 3)(x + 3)", D: "(x + 3)^2", Key: ChoiceLabel.C),
            (No: 5, Stem: "What is the y-intercept of y = -2x + 7?", A: "-2", B: "2", C: "5", D: "7", Key: ChoiceLabel.D)
        };

        using (var writeContext = database.CreateContext())
        {
            var repo = new EfQuestionChoiceRepository(writeContext);
            foreach (var item in demoQuestions)
            {
                var nextNo = await repo.GetNextQuestionNoAsync(teacher.UserId, quiz.QuizId);
                Assert.Equal(item.No, nextNo);

                var question = BuildCompleteQuestion(
                    quiz.QuizId,
                    item.No,
                    item.Stem,
                    item.A,
                    item.B,
                    item.C,
                    item.D,
                    item.Key);

                await repo.AddQuestionWithChoicesAsync(teacher.UserId, question);
            }
        }

        SqliteConnection.ClearAllPools();

        using var freshContext = database.CreateContext();
        var readRepo = new EfQuestionChoiceRepository(freshContext);
        var reloaded = await readRepo.GetOwnedQuizQuestionsAsync(teacher.UserId, quiz.QuizId);

        Assert.Equal(5, reloaded.Count);
        Assert.Equal(5, await freshContext.Questions.CountAsync(q => q.QuizId == quiz.QuizId));
        Assert.Equal(20, await freshContext.Choices.CountAsync(c => c.Question!.QuizId == quiz.QuizId));
        Assert.Equal(5, await freshContext.Choices.CountAsync(c => c.Question!.QuizId == quiz.QuizId && c.IsCorrect));

        for (var i = 0; i < demoQuestions.Length; i++)
        {
            Assert.Equal(demoQuestions[i].No, reloaded[i].QuestionNo);
            Assert.Equal(demoQuestions[i].Stem, reloaded[i].Stem);
            Assert.Equal(
                new[] { ChoiceLabel.A, ChoiceLabel.B, ChoiceLabel.C, ChoiceLabel.D },
                reloaded[i].Choices.Select(c => c.Label));
            var correctChoice = Assert.Single(reloaded[i].Choices, c => c.IsCorrect);
            Assert.Equal(demoQuestions[i].Key, correctChoice.Label);
        }
    }

    [Fact]
    public async Task Q12_DuplicateCorrectKeyOnSameQuestion_BlockedByPartialUniqueIndexOnInsertAndUpdate()
    {
        using var database = new SqliteTestDatabase();
        var (_, quiz) = await SeedTeacherAndDraftQuizAsync(database);

        int partialQuestionId;
        using (var context = database.CreateContext())
        {
            var question = Question.Create(quiz.QuizId, 1, "Single key question");
            question.AddChoice(Choice.Create(ChoiceLabel.A, "Alpha", false));
            question.AddChoice(Choice.Create(ChoiceLabel.B, "Beta", true));
            question.AddChoice(Choice.Create(ChoiceLabel.C, "Gamma", false));
            context.Questions.Add(question);
            await context.SaveChangesAsync();
            partialQuestionId = question.QuestionId;
        }

        using (var context = database.CreateContext())
        {
            // Attempt to insert a 4th choice also marked correct via EF
            context.Choices.Add(Choice.CreateForQuestion(partialQuestionId, ChoiceLabel.D, "Delta", isCorrect: true));
            var efEx = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            Assert.Contains("UNIQUE constraint failed", efEx.InnerException?.Message ?? efEx.Message, StringComparison.OrdinalIgnoreCase);
            context.ChangeTracker.Clear();

            // Attempt to flip existing non-correct choice A to correct via raw SQL
            var sqlEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE choices SET is_correct = {1} WHERE question_id = {partialQuestionId} AND label = {"A"};"));
            Assert.Contains("UNIQUE constraint failed", sqlEx.Message, StringComparison.OrdinalIgnoreCase);
        }

        using var verifyContext = database.CreateContext();
        var choices = await verifyContext.Choices
            .AsNoTracking()
            .Where(c => c.QuestionId == partialQuestionId)
            .OrderBy(c => c.Label)
            .ToListAsync();
        Assert.Equal(3, choices.Count);
        var singleKey = Assert.Single(choices, c => c.IsCorrect);
        Assert.Equal(ChoiceLabel.B, singleKey.Label);
    }

    [Fact]
    public async Task AtomicRollback_WhenMidWriteChoiceInsertFails_LeavesZeroOrphanQuestionsOrChoices()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, quiz) = await SeedTeacherAndDraftQuizAsync(database);

        using (var setupContext = database.CreateContext())
        {
            // Simulate a mid-write DB failure on the 3rd choice ('C') after Question + Choices A & B were inserted
            await setupContext.Database.ExecuteSqlRawAsync(
                """
                CREATE TRIGGER trg_test_fail_on_choice_c
                BEFORE INSERT ON choices
                FOR EACH ROW
                WHEN NEW.label = 'C'
                BEGIN
                    SELECT RAISE(ABORT, 'SIMULATED_MID_WRITE_FAILURE');
                END;
                """);
        }

        using (var writeContext = database.CreateContext())
        {
            var repo = new EfQuestionChoiceRepository(writeContext);
            var question = BuildCompleteQuestion(
                quiz.QuizId,
                1,
                "Must rollback atomically",
                "A text",
                "B text",
                "C text",
                "D text",
                ChoiceLabel.A);

            var ex = await Assert.ThrowsAsync<DbUpdateException>(() =>
                repo.AddQuestionWithChoicesAsync(teacher.UserId, question));

            Assert.Contains("SIMULATED_MID_WRITE_FAILURE", ex.InnerException?.Message ?? ex.Message, StringComparison.Ordinal);
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(0, await verifyContext.Questions.CountAsync());
        Assert.Equal(0, await verifyContext.Choices.CountAsync());
    }

    [Fact]
    public async Task InvalidLabelsDuplicateNumbersAndBlankText_RejectedWithZeroOrphanRows()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, quiz1) = await SeedTeacherAndDraftQuizAsync(database, "Quiz One");

        int quiz2Id;
        int q1Id;
        using (var context = database.CreateContext())
        {
            var quiz2 = Quiz.CreateDraft(teacher.UserId, "Quiz Two");
            context.Quizzes.Add(quiz2);
            await context.SaveChangesAsync();
            quiz2Id = quiz2.QuizId;

            var repo = new EfQuestionChoiceRepository(context);
            var q1 = await repo.AddQuestionWithChoicesAsync(
                teacher.UserId,
                BuildCompleteQuestion(quiz1.QuizId, 1, "Q1 in Quiz 1", "A1", "B1", "C1", "D1", ChoiceLabel.A));
            q1Id = q1.QuestionId;

            // Same question_no = 1 in a DIFFERENT quiz is valid
            var q1InQuiz2 = await repo.AddQuestionWithChoicesAsync(
                teacher.UserId,
                BuildCompleteQuestion(quiz2Id, 1, "Q1 in Quiz 2", "A2", "B2", "C2", "D2", ChoiceLabel.B));
            Assert.Equal(1, q1InQuiz2.QuestionNo);

            // Duplicate question_no = 1 in Quiz 1 fails and leaves 0 orphan choices
            await Assert.ThrowsAsync<DbUpdateException>(() =>
                repo.AddQuestionWithChoicesAsync(
                    teacher.UserId,
                    BuildCompleteQuestion(quiz1.QuizId, 1, "Duplicate Q1", "X", "Y", "Z", "W", ChoiceLabel.C)));

            // Incomplete question (<4 choices) rejected before writing anything
            var incomplete = Question.Create(quiz1.QuizId, 2, "Incomplete 3 choices");
            incomplete.AddChoice(Choice.Create(ChoiceLabel.A, "A", true));
            incomplete.AddChoice(Choice.Create(ChoiceLabel.B, "B", false));
            incomplete.AddChoice(Choice.Create(ChoiceLabel.C, "C", false));
            await Assert.ThrowsAsync<ArgumentException>(() =>
                repo.AddQuestionWithChoicesAsync(teacher.UserId, incomplete));
        }

        using (var context = database.CreateContext())
        {
            // Invalid labels: E, lowercase a, empty, digit
            foreach (var badLabel in new[] { "E", "a", "", "1" })
            {
                var ex = await Assert.ThrowsAsync<SqliteException>(() =>
                    context.Database.ExecuteSqlInterpolatedAsync(
                        $"INSERT INTO choices (question_id, label, choice_text, is_correct) VALUES ({q1Id}, {badLabel}, {"Text"}, {0});"));
                Assert.Contains("CHECK constraint failed", ex.Message, StringComparison.OrdinalIgnoreCase);
            }

            // Blank stem and blank choice text (SQLite trim() strips spaces; Domain Trim() strips tabs/newlines too)
            Assert.Throws<ArgumentException>(() => Question.Create(quiz1.QuizId, 2, "   \t\r\n "));
            Assert.Throws<ArgumentException>(() => Choice.Create(ChoiceLabel.A, "   \t\r\n ", false));

            foreach (var blankText in new[] { "", "   " })
            {
                var blankStemEx = await Assert.ThrowsAsync<SqliteException>(() =>
                    context.Database.ExecuteSqlInterpolatedAsync(
                        $"INSERT INTO questions (quiz_id, question_no, stem) VALUES ({quiz1.QuizId}, {2}, {blankText});"));
                Assert.Contains("CHECK constraint failed", blankStemEx.Message, StringComparison.OrdinalIgnoreCase);

                var blankChoiceEx = await Assert.ThrowsAsync<SqliteException>(() =>
                    context.Database.ExecuteSqlInterpolatedAsync(
                        $"UPDATE choices SET choice_text = {blankText} WHERE question_id = {q1Id} AND label = {"A"};"));
                Assert.Contains("CHECK constraint failed", blankChoiceEx.Message, StringComparison.OrdinalIgnoreCase);
            }

            // Non-positive question numbers
            foreach (var badNo in new[] { 0, -1 })
            {
                await Assert.ThrowsAsync<SqliteException>(() =>
                    context.Database.ExecuteSqlInterpolatedAsync(
                        $"INSERT INTO questions (quiz_id, question_no, stem) VALUES ({quiz1.QuizId}, {badNo}, {"Valid stem"});"));
            }
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(2, await verifyContext.Questions.CountAsync());
        Assert.Equal(8, await verifyContext.Choices.CountAsync());
    }
}
