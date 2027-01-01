using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class QuestionChoicePersistenceIntegrationTests
{
    private static async Task<(User TeacherA, User TeacherB, User Student, Quiz DraftQuiz)> SeedFixtureAsync(
        SqliteTestDatabase database)
    {
        using var context = database.CreateContext();
        var hasher = new IdentityPasswordHasher();
        await new DatabaseSeeder(context, hasher).SeedUsersAsync("Demo@123");

        var teacherB = new User("teacher2", "Prof. Owen Grant", UserRole.Teacher, hasher.HashPassword("teacher2", "Demo@123"));
        context.Users.Add(teacherB);
        await context.SaveChangesAsync();

        var teacherA = await context.Users.SingleAsync(u => u.Username == "teacher1");
        var student = await context.Users.SingleAsync(u => u.Username == "student1");

        var quiz = Quiz.CreateDraft(teacherA.UserId, "Week 1 Math Quiz");
        context.Quizzes.Add(quiz);
        await context.SaveChangesAsync();

        return (teacherA, teacherB, student, quiz);
    }

    private static Question BuildCompleteQuestion(int quizId, int questionNo, string stem, ChoiceLabel correctLabel)
        => Question.CreateWithFourChoices(
            quizId,
            questionNo,
            stem,
            [
                Choice.Create(ChoiceLabel.A, $"Choice A for Q{questionNo}", correctLabel == ChoiceLabel.A),
                Choice.Create(ChoiceLabel.B, $"Choice B for Q{questionNo}", correctLabel == ChoiceLabel.B),
                Choice.Create(ChoiceLabel.C, $"Choice C for Q{questionNo}", correctLabel == ChoiceLabel.C),
                Choice.Create(ChoiceLabel.D, $"Choice D for Q{questionNo}", correctLabel == ChoiceLabel.D)
            ]);

    [Fact]
    public async Task AddQuestionWithChoicesAsync_PersistsAtomicallyAndReloadsOnFreshConnection()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, _, quiz) = await SeedFixtureAsync(database);

        int savedQuestionId;
        using (var context = database.CreateContext())
        {
            var repository = new EfQuestionChoiceRepository(context);
            var nextNo = await repository.GetNextQuestionNoAsync(teacherA.UserId, quiz.QuizId);
            Assert.Equal(1, nextNo);

            var question = BuildCompleteQuestion(quiz.QuizId, nextNo, "Solve 2x + 5 = 13.", ChoiceLabel.B);
            var saved = await repository.AddQuestionWithChoicesAsync(teacherA.UserId, question);
            savedQuestionId = saved.QuestionId;
            Assert.True(savedQuestionId > 0);
            Assert.Equal(2, await repository.GetNextQuestionNoAsync(teacherA.UserId, quiz.QuizId));
        }

        SqliteConnection.ClearAllPools();

        using var readContext = database.CreateContext();
        var readRepo = new EfQuestionChoiceRepository(readContext);
        var ownedQuestions = await readRepo.GetOwnedQuizQuestionsAsync(teacherA.UserId, quiz.QuizId);

        var reloaded = Assert.Single(ownedQuestions);
        Assert.Equal(savedQuestionId, reloaded.QuestionId);
        Assert.Equal(1, reloaded.QuestionNo);
        Assert.Equal("Solve 2x + 5 = 13.", reloaded.Stem);
        Assert.Equal(4, reloaded.Choices.Count);
        Assert.Equal(
            new[] { ChoiceLabel.A, ChoiceLabel.B, ChoiceLabel.C, ChoiceLabel.D },
            reloaded.Choices.Select(c => c.Label));
        var correctChoice = Assert.Single(reloaded.Choices, c => c.IsCorrect);
        Assert.Equal(ChoiceLabel.B, correctChoice.Label);
    }

    [Fact]
    public async Task PartialUniqueIndex_RejectsSecondCorrectChoiceOnSameQuestion()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, _, quiz) = await SeedFixtureAsync(database);

        int questionId;
        using (var context = database.CreateContext())
        {
            var repository = new EfQuestionChoiceRepository(context);
            var saved = await repository.AddQuestionWithChoicesAsync(
                teacherA.UserId,
                BuildCompleteQuestion(quiz.QuizId, 1, "Question with key B", ChoiceLabel.B));
            questionId = saved.QuestionId;
        }

        using (var context = database.CreateContext())
        {
            var exception = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE choices SET is_correct = 1 WHERE question_id = {questionId} AND label = {"A"};"));

            Assert.Contains("UNIQUE constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
        }

        using var verificationContext = database.CreateContext();
        var correctCount = await verificationContext.Choices
            .CountAsync(choice => choice.QuestionId == questionId && choice.IsCorrect);
        Assert.Equal(1, correctCount);
    }

    [Fact]
    public async Task UniqueConstraints_RejectDuplicateQuestionNoAndDuplicateChoiceLabel()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, _, quiz) = await SeedFixtureAsync(database);

        int questionId;
        using (var context = database.CreateContext())
        {
            var repository = new EfQuestionChoiceRepository(context);
            var saved = await repository.AddQuestionWithChoicesAsync(
                teacherA.UserId,
                BuildCompleteQuestion(quiz.QuizId, 1, "First Q1", ChoiceLabel.A));
            questionId = saved.QuestionId;
        }

        using (var context = database.CreateContext())
        {
            var repository = new EfQuestionChoiceRepository(context);
            var duplicateNoException = await Assert.ThrowsAsync<DbUpdateException>(() =>
                repository.AddQuestionWithChoicesAsync(
                    teacherA.UserId,
                    BuildCompleteQuestion(quiz.QuizId, 1, "Duplicate Q1", ChoiceLabel.C)));
            Assert.Contains("UNIQUE", duplicateNoException.InnerException?.Message ?? duplicateNoException.Message, StringComparison.OrdinalIgnoreCase);
        }

        using (var context = database.CreateContext())
        {
            var duplicateLabelException = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO choices (question_id, label, choice_text, is_correct) VALUES ({questionId}, {"A"}, {"Duplicate A"}, {0});"));
            Assert.Contains("UNIQUE constraint failed", duplicateLabelException.Message, StringComparison.OrdinalIgnoreCase);
        }

        using var verificationContext = database.CreateContext();
        Assert.Equal(1, await verificationContext.Questions.CountAsync());
        Assert.Equal(4, await verificationContext.Choices.CountAsync());
    }

    [Fact]
    public async Task CheckConstraints_RejectInvalidQuestionAndChoiceValues()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, _, quiz) = await SeedFixtureAsync(database);

        int questionId;
        using (var context = database.CreateContext())
        {
            var repository = new EfQuestionChoiceRepository(context);
            var saved = await repository.AddQuestionWithChoicesAsync(
                teacherA.UserId,
                BuildCompleteQuestion(quiz.QuizId, 1, "Valid stem", ChoiceLabel.A));
            questionId = saved.QuestionId;
        }

        using (var context = database.CreateContext())
        {
            await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO questions (quiz_id, question_no, stem) VALUES ({quiz.QuizId}, {0}, {"Invalid zero number"});"));

            await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO questions (quiz_id, question_no, stem) VALUES ({quiz.QuizId}, {2}, {"   "});"));

            await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO choices (question_id, label, choice_text, is_correct) VALUES ({questionId}, {"E"}, {"Invalid label"}, {0});"));

            await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE choices SET choice_text = {"   "} WHERE question_id = {questionId} AND label = {"A"};"));

            await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE choices SET is_correct = {2} WHERE question_id = {questionId} AND label = {"B"};"));
        }

        using var verificationContext = database.CreateContext();
        Assert.Equal(1, await verificationContext.Questions.CountAsync());
        Assert.Equal(4, await verificationContext.Choices.CountAsync());
    }

    [Fact]
    public async Task ForeignKeyConstraints_RejectOrphanQuestionAndOrphanChoice()
    {
        using var database = new SqliteTestDatabase();

        using var context = database.CreateContext();
        var orphanQuestionEx = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlRawAsync(
                "INSERT INTO questions (quiz_id, question_no, stem) VALUES (99999, 1, 'Orphan question');"));
        Assert.Contains("FOREIGN KEY constraint failed", orphanQuestionEx.Message, StringComparison.OrdinalIgnoreCase);

        var orphanChoiceEx = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlRawAsync(
                "INSERT INTO choices (question_id, label, choice_text, is_correct) VALUES (99999, 'A', 'Orphan choice', 0);"));
        Assert.Contains("FOREIGN KEY constraint failed", orphanChoiceEx.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Repository_EnforcesOwnerIsolationAndDeniesOtherTeacherOrStudent()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, teacherB, student, quiz) = await SeedFixtureAsync(database);

        using (var context = database.CreateContext())
        {
            var repository = new EfQuestionChoiceRepository(context);
            await repository.AddQuestionWithChoicesAsync(
                teacherA.UserId,
                BuildCompleteQuestion(quiz.QuizId, 1, "Owner question", ChoiceLabel.A));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                repository.AddQuestionWithChoicesAsync(
                    teacherB.UserId,
                    BuildCompleteQuestion(quiz.QuizId, 2, "Cross-teacher inject", ChoiceLabel.B)));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                repository.AddQuestionWithChoicesAsync(
                    student.UserId,
                    BuildCompleteQuestion(quiz.QuizId, 2, "Student inject", ChoiceLabel.B)));

            await Assert.ThrowsAsync<UnauthorizedAccessException>(() =>
                repository.GetNextQuestionNoAsync(teacherB.UserId, quiz.QuizId));

            var teacherBRead = await repository.GetOwnedQuizQuestionsAsync(teacherB.UserId, quiz.QuizId);
            Assert.Empty(teacherBRead);

            var studentRead = await repository.GetOwnedQuizQuestionsAsync(student.UserId, quiz.QuizId);
            Assert.Empty(studentRead);
        }

        using var verificationContext = database.CreateContext();
        Assert.Equal(1, await verificationContext.Questions.CountAsync());
        Assert.Equal(4, await verificationContext.Choices.CountAsync());
    }

    [Fact]
    public async Task AddQuestionsAndChoicesMigration_DownAndUpRoundtrip_RestoresTablesAndPartialIndex()
    {
        using var database = new SqliteTestDatabase();

        using (var context = database.CreateContext())
        {
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync("20261230145359_AddQuizzes");
        }

        await using (var connection = new SqliteConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name IN ('questions', 'choices', 'idx_one_correct_choice_per_question');";
            Assert.Equal(0L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
        }

        using (var context = database.CreateContext())
        {
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync();
        }

        await using (var connection = new SqliteConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name IN ('questions', 'choices', 'idx_one_correct_choice_per_question');";
            Assert.Equal(3L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
        }
    }
}
