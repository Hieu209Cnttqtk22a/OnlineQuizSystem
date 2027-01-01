using System.Data.Common;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OnlineQuiz.Application.Contracts.Student;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class StudentResultReadIntegrationTests
{
    private sealed class SqlCaptureInterceptor : DbCommandInterceptor
    {
        public List<string> ExecutedCommands { get; } = [];

        public override ValueTask<InterceptionResult<DbDataReader>> ReaderExecutingAsync(
            DbCommand command,
            CommandEventData eventData,
            InterceptionResult<DbDataReader> result,
            CancellationToken cancellationToken = default)
        {
            ExecutedCommands.Add(command.CommandText);
            return base.ReaderExecutingAsync(command, eventData, result, cancellationToken);
        }
    }

    private static async Task<(User Teacher, User Student1, User Student2, Quiz PublishedQuiz, List<Question> Questions)>
        SeedPublishedFiveQuestionQuizAsync(SqliteTestDatabase database)
    {
        using var context = database.CreateContext();
        await new DatabaseSeeder(context, new IdentityPasswordHasher()).SeedUsersAsync("Demo@123");

        var teacher = await context.Users.SingleAsync(u => u.Username == "teacher1");
        var student1 = await context.Users.SingleAsync(u => u.Username == "student1");
        var student2 = await context.Users.SingleAsync(u => u.Username == "student2");

        var quiz = Quiz.CreateDraft(teacher.UserId, "Week 1 Math Quiz");
        context.Quizzes.Add(quiz);
        await context.SaveChangesAsync();

        var keys = new[] { ChoiceLabel.B, ChoiceLabel.D, ChoiceLabel.A, ChoiceLabel.C, ChoiceLabel.D };
        var qRepo = new EfQuestionChoiceRepository(context);
        var questions = new List<Question>();
        for (var i = 0; i < keys.Length; i++)
        {
            var qNo = i + 1;
            var key = keys[i];
            var q = await qRepo.AddQuestionWithChoicesAsync(
                teacher.UserId,
                Question.CreateWithFourChoices(
                    quiz.QuizId,
                    qNo,
                    $"Math Q{qNo}",
                    [
                        Choice.Create(ChoiceLabel.A, "A", key == ChoiceLabel.A),
                        Choice.Create(ChoiceLabel.B, "B", key == ChoiceLabel.B),
                        Choice.Create(ChoiceLabel.C, "C", key == ChoiceLabel.C),
                        Choice.Create(ChoiceLabel.D, "D", key == ChoiceLabel.D)
                    ]));
            questions.Add(q);
        }

        var publisher = new EfQuizPublishPersistence(context);
        Assert.True((await publisher.PublishOwnedDraftAsync(teacher.UserId, quiz.QuizId)).Succeeded);

        return (teacher, student1, student2, quiz, questions);
    }

    private static List<SelectedAnswerInput> BuildSelectionsWithExactCorrectCount(List<Question> questions, int correctCount)
    {
        var list = new List<SelectedAnswerInput>();
        for (var i = 0; i < questions.Count; i++)
        {
            var q = questions[i];
            var choice = i < correctCount
                ? q.Choices.Single(c => c.IsCorrect)
                : q.Choices.First(c => !c.IsCorrect);
            list.Add(new SelectedAnswerInput(q.QuestionId, choice.ChoiceId));
        }

        return list;
    }

    [Fact]
    public async Task Q25_ListOwnedGradedHistoryAsync_ReturnsNewestFirstAndExcludesOtherStudentsAndNonGraded()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, student1, student2, quiz, questions) = await SeedPublishedFiveQuestionQuizAsync(database);

        int student1Attempt1Id;
        int student1Attempt2Id;
        int student1SubmittedId;
        int student1InProgressId;
        int student2AttemptId;

        var t1 = new DateTime(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc);
        var t2 = new DateTime(2026, 12, 30, 11, 0, 0, DateTimeKind.Utc);
        var t3 = new DateTime(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);

        using (var context = database.CreateContext())
        {
            var attemptRepo = new EfAttemptPersistenceRepository(context);
            var gradingRepo = new EfGradingPersistenceRepository(context);

            // student1 Attempt 1: 4/5 = 80% at t1
            student1Attempt1Id = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, student1Attempt1Id, BuildSelectionsWithExactCorrectCount(questions, 4), t1)).Succeeded);
            Assert.True((await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(student1Attempt1Id, t1)).Succeeded);

            // student1 Attempt 2: 5/5 = 100% at t2 (newer!)
            student1Attempt2Id = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, student1Attempt2Id, BuildSelectionsWithExactCorrectCount(questions, 5), t2)).Succeeded);
            Assert.True((await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(student1Attempt2Id, t2)).Succeeded);

            // student1 Attempt 3: Submitted (ungraded) — MUST NOT appear in Graded history
            student1SubmittedId = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, student1SubmittedId, BuildSelectionsWithExactCorrectCount(questions, 2), t3)).Succeeded);

            // student1 Attempt 4: In Progress — MUST NOT appear in Graded history
            student1InProgressId = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;

            // student2 Attempt 1: 3/5 = 60% at t3 — MUST NOT appear in student1's history
            student2AttemptId = (await attemptRepo.StartAttemptAsync(student2.UserId, quiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student2.UserId, student2AttemptId, BuildSelectionsWithExactCorrectCount(questions, 3), t3)).Succeeded);
            Assert.True((await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(student2AttemptId, t3)).Succeeded);
        }

        var interceptor = new SqlCaptureInterceptor();
        var options = new DbContextOptionsBuilder<QuizDbContext>()
            .UseSqlite(database.ConnectionString)
            .AddInterceptors(interceptor)
            .Options;

        using var readContext = new QuizDbContext(options);
        var resultRepo = new EfStudentResultReadRepository(readContext);

        var student1History = await resultRepo.ListOwnedGradedHistoryAsync(student1.UserId);
        Assert.Equal(2, student1History.Count);
        Assert.Equal(student1Attempt2Id, student1History[0].AttemptId);
        Assert.Equal(100.00m, student1History[0].ScorePct);
        Assert.Equal(5, student1History[0].CorrectCount);
        Assert.Equal(5, student1History[0].TotalCount);
        Assert.Equal("Week 1 Math Quiz", student1History[0].QuizTitle);

        Assert.Equal(student1Attempt1Id, student1History[1].AttemptId);
        Assert.Equal(80.00m, student1History[1].ScorePct);
        Assert.Equal(4, student1History[1].CorrectCount);

        // Owner isolation & non-Graded exclusion
        var ownResult = await resultRepo.GetOwnedGradedAttemptResultAsync(student1.UserId, student1Attempt2Id);
        Assert.NotNull(ownResult);
        Assert.Equal(100.00m, ownResult.ScorePct);

        Assert.Null(await resultRepo.GetOwnedGradedAttemptResultAsync(student1.UserId, student2AttemptId));
        Assert.Null(await resultRepo.GetOwnedGradedAttemptResultAsync(student1.UserId, student1SubmittedId));
        Assert.Null(await resultRepo.GetOwnedGradedAttemptResultAsync(student1.UserId, student1InProgressId));
        Assert.Null(await resultRepo.GetOwnedGradedAttemptResultAsync(teacher.UserId, student1Attempt2Id));
        Assert.Empty(await resultRepo.ListOwnedGradedHistoryAsync(teacher.UserId));

        // student2 sees only their own 60% attempt
        var student2History = await resultRepo.ListOwnedGradedHistoryAsync(student2.UserId);
        var s2Item = Assert.Single(student2History);
        Assert.Equal(student2AttemptId, s2Item.AttemptId);
        Assert.Equal(60.00m, s2Item.ScorePct);

        // Verify queries read from v_attempt_summary and never touch is_correct or password_hash
        Assert.Contains(interceptor.ExecutedCommands, sql => sql.Contains("v_attempt_summary", StringComparison.OrdinalIgnoreCase));
        Assert.All(interceptor.ExecutedCommands, sql =>
        {
            Assert.DoesNotContain("is_correct", sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("password_hash", sql, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task HistoryOrdering_UsesAttemptIdDescendingTieBreakerWhenGradedAtMatches()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, _, quiz, questions) = await SeedPublishedFiveQuestionQuizAsync(database);

        var sameTimestamp = new DateTime(2026, 12, 30, 14, 0, 0, DateTimeKind.Utc);
        int firstId;
        int secondId;
        using (var context = database.CreateContext())
        {
            var attemptRepo = new EfAttemptPersistenceRepository(context);
            var gradingRepo = new EfGradingPersistenceRepository(context);

            firstId = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, firstId, BuildSelectionsWithExactCorrectCount(questions, 3), sameTimestamp)).Succeeded);
            Assert.True((await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(firstId, sameTimestamp)).Succeeded);

            secondId = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, secondId, BuildSelectionsWithExactCorrectCount(questions, 5), sameTimestamp)).Succeeded);
            Assert.True((await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(secondId, sameTimestamp)).Succeeded);
        }

        using var readContext = database.CreateContext();
        var resultRepo = new EfStudentResultReadRepository(readContext);
        var history = await resultRepo.ListOwnedGradedHistoryAsync(student1.UserId);

        Assert.Equal(new[] { secondId, firstId }, history.Select(h => h.AttemptId));
    }

    [Fact]
    public async Task AddAttemptSummaryViewMigration_DownAndUpRoundtrip_DropsAndRestoresView()
    {
        using var database = new SqliteTestDatabase();

        using (var context = database.CreateContext())
        {
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync("20261230153113_AddGradedAttemptImmutabilityTriggers");
        }

        await using (var connection = new SqliteConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'view' AND name = 'v_attempt_summary';";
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
            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE type = 'view' AND name = 'v_attempt_summary';";
            Assert.Equal(1L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
        }
    }
}
