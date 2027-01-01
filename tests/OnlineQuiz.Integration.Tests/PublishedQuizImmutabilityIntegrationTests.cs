using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class PublishedQuizImmutabilityIntegrationTests
{
    private static async Task<(User TeacherA, User TeacherB, User Student)> SeedUsersAsync(SqliteTestDatabase database)
    {
        using var context = database.CreateContext();
        var hasher = new IdentityPasswordHasher();
        await new DatabaseSeeder(context, hasher).SeedUsersAsync("Demo@123");

        var teacherB = new User("teacher2", "Prof. Owen Grant", UserRole.Teacher, hasher.HashPassword("teacher2", "Demo@123"));
        context.Users.Add(teacherB);
        await context.SaveChangesAsync();

        var teacherA = await context.Users.AsNoTracking().SingleAsync(u => u.Username == "teacher1");
        var student = await context.Users.AsNoTracking().SingleAsync(u => u.Username == "student1");
        return (teacherA, teacherB, student);
    }

    private static Question BuildCompleteQuestion(int quizId, int questionNo, ChoiceLabel correctLabel = ChoiceLabel.B)
        => Question.CreateWithFourChoices(
            quizId,
            questionNo,
            $"Question {questionNo} stem",
            [
                Choice.Create(ChoiceLabel.A, "Choice A", correctLabel == ChoiceLabel.A),
                Choice.Create(ChoiceLabel.B, "Choice B", correctLabel == ChoiceLabel.B),
                Choice.Create(ChoiceLabel.C, "Choice C", correctLabel == ChoiceLabel.C),
                Choice.Create(ChoiceLabel.D, "Choice D", correctLabel == ChoiceLabel.D)
            ]);

    [Fact]
    public async Task Q10_ZeroQuestionQuiz_CannotBePublishedByServiceOrRawSql()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, _) = await SeedUsersAsync(database);

        int quizId;
        using (var context = database.CreateContext())
        {
            var quiz = Quiz.CreateDraft(teacherA.UserId, "Empty Draft");
            context.Quizzes.Add(quiz);
            await context.SaveChangesAsync();
            quizId = quiz.QuizId;
        }

        using (var context = database.CreateContext())
        {
            var publisher = new EfQuizPublishPersistence(context);
            var result = await publisher.PublishOwnedDraftAsync(teacherA.UserId, quizId);
            Assert.Equal(QuizPublishPersistenceStatus.InvalidQuiz, result.Status);
            Assert.False(result.Succeeded);
            Assert.Contains("PUBLISH_INVALID", result.ErrorMessage ?? string.Empty, StringComparison.Ordinal);

            var sqlEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE quizzes SET status = {"Published"} WHERE quiz_id = {quizId};"));
            Assert.Contains("PUBLISH_INVALID", sqlEx.Message, StringComparison.Ordinal);
        }

        using var verifyContext = database.CreateContext();
        var quizAfter = await verifyContext.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == quizId);
        Assert.Equal(QuizStatus.Draft, quizAfter.Status);
        Assert.Null(quizAfter.PublishedAtUtc);
    }

    [Fact]
    public async Task DirectInsertWithPublishedStatus_RejectedByTrigger()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, _) = await SeedUsersAsync(database);

        using var context = database.CreateContext();
        var sqlEx = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO quizzes (teacher_id, title, status) VALUES ({teacherA.UserId}, {"Bypass Publish"}, {"Published"});"));
        Assert.Contains("PUBLISH_INVALID", sqlEx.Message, StringComparison.Ordinal);
        Assert.Equal(0, await context.Quizzes.CountAsync());
    }

    [Fact]
    public async Task Q14_IncompleteQuestionFewerThanFourChoicesOrNoCorrectKey_CannotBePublished()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, _) = await SeedUsersAsync(database);

        int quizThreeChoicesId;
        int quizZeroKeysId;
        using (var context = database.CreateContext())
        {
            var quizThreeChoices = Quiz.CreateDraft(teacherA.UserId, "Q");
            var quizZeroKeys = Quiz.CreateDraft(teacherA.UserId, "Zero Keys Draft");
            context.Quizzes.AddRange(quizThreeChoices, quizZeroKeys);
            await context.SaveChangesAsync();

            var partialQuestion = Question.Create(quizThreeChoices.QuizId, 1, "Three choices only");
            partialQuestion.AddChoice(Choice.Create(ChoiceLabel.A, "Nucleus", false));
            partialQuestion.AddChoice(Choice.Create(ChoiceLabel.B, "Mitochondrion", true));
            partialQuestion.AddChoice(Choice.Create(ChoiceLabel.C, "Golgi", false));
            context.Questions.Add(partialQuestion);

            var noKeyQuestion = Question.Create(quizZeroKeys.QuizId, 1, "Four choices no key");
            noKeyQuestion.AddChoice(Choice.Create(ChoiceLabel.A, "One", false));
            noKeyQuestion.AddChoice(Choice.Create(ChoiceLabel.B, "Two", false));
            noKeyQuestion.AddChoice(Choice.Create(ChoiceLabel.C, "Three", false));
            noKeyQuestion.AddChoice(Choice.Create(ChoiceLabel.D, "Four", false));
            context.Questions.Add(noKeyQuestion);

            await context.SaveChangesAsync();
            quizThreeChoicesId = quizThreeChoices.QuizId;
            quizZeroKeysId = quizZeroKeys.QuizId;
        }

        using (var context = database.CreateContext())
        {
            var publisher = new EfQuizPublishPersistence(context);

            var threeChoicesResult = await publisher.PublishOwnedDraftAsync(teacherA.UserId, quizThreeChoicesId);
            Assert.Equal(QuizPublishPersistenceStatus.InvalidQuiz, threeChoicesResult.Status);

            var rawThreeEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE quizzes SET status = {"Published"} WHERE quiz_id = {quizThreeChoicesId};"));
            Assert.Contains("PUBLISH_INVALID", rawThreeEx.Message, StringComparison.Ordinal);

            var zeroKeysResult = await publisher.PublishOwnedDraftAsync(teacherA.UserId, quizZeroKeysId);
            Assert.Equal(QuizPublishPersistenceStatus.InvalidQuiz, zeroKeysResult.Status);

            var rawZeroKeyEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE quizzes SET status = {"Published"} WHERE quiz_id = {quizZeroKeysId};"));
            Assert.Contains("PUBLISH_INVALID", rawZeroKeyEx.Message, StringComparison.Ordinal);
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(QuizStatus.Draft, (await verifyContext.Quizzes.SingleAsync(q => q.QuizId == quizThreeChoicesId)).Status);
        Assert.Equal(QuizStatus.Draft, (await verifyContext.Quizzes.SingleAsync(q => q.QuizId == quizZeroKeysId)).Status);
    }

    [Fact]
    public async Task Q16_Q18_Q19_Q20_ValidQuizPublishesWithOneQuestionAndLocksAllMutations()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, teacherB, student) = await SeedUsersAsync(database);

        int quizId;
        int questionId;
        int choiceAId;
        using (var context = database.CreateContext())
        {
            var quiz = Quiz.CreateDraft(teacherA.UserId, "Week 1 Math Quiz");
            context.Quizzes.Add(quiz);
            await context.SaveChangesAsync();
            quizId = quiz.QuizId;

            var repo = new EfQuestionChoiceRepository(context);
            var savedQuestion = await repo.AddQuestionWithChoicesAsync(
                teacherA.UserId,
                BuildCompleteQuestion(quizId, 1, ChoiceLabel.B));
            questionId = savedQuestion.QuestionId;
            choiceAId = savedQuestion.Choices.Single(c => c.Label == ChoiceLabel.A).ChoiceId;
        }

        using (var context = database.CreateContext())
        {
            var publisher = new EfQuizPublishPersistence(context);

            Assert.Equal(QuizPublishPersistenceStatus.Forbidden, (await publisher.PublishOwnedDraftAsync(teacherB.UserId, quizId)).Status);
            Assert.Equal(QuizPublishPersistenceStatus.Forbidden, (await publisher.PublishOwnedDraftAsync(student.UserId, quizId)).Status);
            Assert.Equal(QuizPublishPersistenceStatus.NotFound, (await publisher.PublishOwnedDraftAsync(teacherA.UserId, 99999)).Status);

            var publishTime = new DateTime(2026, 12, 30, 14, 0, 0, DateTimeKind.Utc);
            var published = await publisher.PublishOwnedDraftAsync(teacherA.UserId, quizId, publishTime);
            Assert.True(published.Succeeded);
            Assert.Equal(QuizPublishPersistenceStatus.Published, published.Status);
            Assert.Equal(quizId, published.QuizId);
            Assert.Equal(publishTime, published.PublishedAtUtc);

            var repeatPublish = await publisher.PublishOwnedDraftAsync(teacherA.UserId, quizId);
            Assert.Equal(QuizPublishPersistenceStatus.AlreadyPublished, repeatPublish.Status);
        }

        using (var context = database.CreateContext())
        {
            // Q18: Edit Published question stem blocked
            var q18Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE questions SET stem = {"Tampered Stem"} WHERE question_id = {questionId};"));
            Assert.Contains("LOCK_VIOLATION", q18Ex.Message, StringComparison.Ordinal);

            // Insert & Delete questions on Published quiz blocked
            var qInsertEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO questions (quiz_id, question_no, stem) VALUES ({quizId}, {2}, {"Extra Question"});"));
            Assert.Contains("LOCK_VIOLATION", qInsertEx.Message, StringComparison.Ordinal);

            var qDeleteEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM questions WHERE question_id = {questionId};"));
            Assert.Contains("LOCK_VIOLATION", qDeleteEx.Message, StringComparison.Ordinal);

            // Q19: Edit Published choice text / key blocked; insert/delete choice blocked
            var q19Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE choices SET is_correct = {1} WHERE choice_id = {choiceAId};"));
            Assert.Contains("LOCK_VIOLATION", q19Ex.Message, StringComparison.Ordinal);

            var cDeleteEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM choices WHERE choice_id = {choiceAId};"));
            Assert.Contains("LOCK_VIOLATION", cDeleteEx.Message, StringComparison.Ordinal);

            var cInsertEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO choices (question_id, label, choice_text, is_correct) VALUES ({questionId}, {"D"}, {"Dup"}, {0});"));
            Assert.Contains("LOCK_VIOLATION", cInsertEx.Message, StringComparison.Ordinal);

            // Q20: Revert Published -> Draft, edit title, or delete quiz blocked
            var q20Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE quizzes SET status = {"Draft"} WHERE quiz_id = {quizId};"));
            Assert.Contains("LOCK_VIOLATION", q20Ex.Message, StringComparison.Ordinal);

            var titleEditEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE quizzes SET title = {"Renamed Published"} WHERE quiz_id = {quizId};"));
            Assert.Contains("LOCK_VIOLATION", titleEditEx.Message, StringComparison.Ordinal);

            var quizDeleteEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM quizzes WHERE quiz_id = {quizId};"));
            Assert.Contains("LOCK_VIOLATION", quizDeleteEx.Message, StringComparison.Ordinal);

            // Repository also refuses adding question to Published quiz
            var repo = new EfQuestionChoiceRepository(context);
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                repo.AddQuestionWithChoicesAsync(teacherA.UserId, BuildCompleteQuestion(quizId, 2, ChoiceLabel.C)));
        }

        using var verifyContext = database.CreateContext();
        var finalQuiz = await verifyContext.Quizzes
            .AsNoTracking()
            .Include(q => q.Questions)
            .ThenInclude(q => q.Choices)
            .SingleAsync(q => q.QuizId == quizId);
        Assert.Equal(QuizStatus.Published, finalQuiz.Status);
        Assert.Equal("Week 1 Math Quiz", finalQuiz.Title);
        Assert.Single(finalQuiz.Questions);
        Assert.Equal("Question 1 stem", finalQuiz.Questions.Single().Stem);
        Assert.Equal(ChoiceLabel.B, finalQuiz.Questions.Single().Choices.Single(c => c.IsCorrect).Label);
    }

    [Fact]
    public async Task Web10_ConcurrentEditAndPublishRace_NeverAllowsPostPublishMutation()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, _) = await SeedUsersAsync(database);

        int quizId;
        int questionId;
        using (var context = database.CreateContext())
        {
            var quiz = Quiz.CreateDraft(teacherA.UserId, "Race Condition Quiz");
            context.Quizzes.Add(quiz);
            await context.SaveChangesAsync();
            quizId = quiz.QuizId;

            var repo = new EfQuestionChoiceRepository(context);
            var question = await repo.AddQuestionWithChoicesAsync(
                teacherA.UserId,
                BuildCompleteQuestion(quizId, 1, ChoiceLabel.A));
            questionId = question.QuestionId;
        }

        // Simulate stale Draft editor having already loaded the quiz while a second request publishes it
        using var editorContext = database.CreateContext();
        var staleQuizCheck = await editorContext.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == quizId);
        Assert.Equal(QuizStatus.Draft, staleQuizCheck.Status);

        using (var publisherContext = database.CreateContext())
        {
            var publisher = new EfQuizPublishPersistence(publisherContext);
            var publishResult = await publisher.PublishOwnedDraftAsync(teacherA.UserId, quizId);
            Assert.True(publishResult.Succeeded);
        }

        // Now stale editor tries to persist a stem change and add a question after Publish committed
        var staleStemEx = await Assert.ThrowsAsync<SqliteException>(() =>
            editorContext.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE questions SET stem = {"Stale Race Edit"} WHERE question_id = {questionId};"));
        Assert.Contains("LOCK_VIOLATION", staleStemEx.Message, StringComparison.Ordinal);

        var staleRepo = new EfQuestionChoiceRepository(editorContext);
        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            staleRepo.AddQuestionWithChoicesAsync(teacherA.UserId, BuildCompleteQuestion(quizId, 2, ChoiceLabel.D)));

        using var verifyContext = database.CreateContext();
        var persistedQuestion = await verifyContext.Questions.AsNoTracking().SingleAsync(q => q.QuestionId == questionId);
        Assert.Equal("Question 1 stem", persistedQuestion.Stem);
        Assert.Equal(1, await verifyContext.Questions.CountAsync(q => q.QuizId == quizId));
    }

    [Fact]
    public async Task AddPublishedQuizTriggersMigration_DownAndUpRoundtrip_DropsAndRestoresAllTriggers()
    {
        using var database = new SqliteTestDatabase();

        using (var context = database.CreateContext())
        {
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync("20261230150521_AddQuestionsAndChoices");
        }

        const string triggerQuery =
            """
            SELECT COUNT(*) FROM sqlite_master
            WHERE type = 'trigger' AND name IN (
                'trg_quiz_prevent_direct_published_insert',
                'trg_quiz_validate_before_publish',
                'trg_quiz_prevent_published_mutation',
                'trg_quiz_prevent_published_delete',
                'trg_question_lock_published_insert',
                'trg_question_lock_published_update',
                'trg_question_lock_published_delete',
                'trg_choice_lock_published_insert',
                'trg_choice_lock_published_update',
                'trg_choice_lock_published_delete'
            );
            """;

        await using (var connection = new SqliteConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = triggerQuery;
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
            cmd.CommandText = triggerQuery;
            Assert.Equal(10L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
        }
    }
}
