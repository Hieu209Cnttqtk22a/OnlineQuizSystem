using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OnlineQuiz.Application.Contracts.Grading;
using OnlineQuiz.Application.Contracts.Student;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class GradingPersistenceAndImmutabilityIntegrationTests
{
    private static async Task<(User Teacher, User Student1, Quiz PublishedQuiz, List<Question> Questions)>
        SeedPublishedFiveQuestionQuizAsync(SqliteTestDatabase database)
    {
        using var context = database.CreateContext();
        await new DatabaseSeeder(context, new IdentityPasswordHasher()).SeedUsersAsync("Demo@123");

        var teacher = await context.Users.SingleAsync(u => u.Username == "teacher1");
        var student1 = await context.Users.SingleAsync(u => u.Username == "student1");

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

        return (teacher, student1, quiz, questions);
    }

    [Fact]
    public async Task Q21_GradingInProgressOrMissingAttempt_RejectedSafely()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, quiz, _) = await SeedPublishedFiveQuestionQuizAsync(database);

        using var context = database.CreateContext();
        var attemptRepo = new EfAttemptPersistenceRepository(context);
        var gradingRepo = new EfGradingPersistenceRepository(context);

        var attemptId = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;

        var inProgressResult = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(attemptId);
        Assert.Equal(GradingPersistenceStatus.InvalidState, inProgressResult.Status);
        Assert.False(inProgressResult.Succeeded);

        var persistInProgressResult = await gradingRepo.PersistGradedScoreAtomicallyAsync(attemptId, 4, 5, 80.0m);
        Assert.Equal(GradingPersistenceStatus.InvalidState, persistInProgressResult.Status);

        Assert.Equal(GradingPersistenceStatus.NotFound, (await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(99999)).Status);
        Assert.Equal(GradingPersistenceStatus.NotFound, (await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(0)).Status);

        var persisted = await context.Attempts.AsNoTracking().SingleAsync(a => a.AttemptId == attemptId);
        Assert.Equal(AttemptStatus.InProgress, persisted.Status);
        Assert.Null(persisted.ScorePct);
    }

    [Fact]
    public async Task Q23_Q24_Web11_GradeFourOfFiveTo80Percent_AndEnforceFullGradedImmutability()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, quiz, questions) = await SeedPublishedFiveQuestionQuizAsync(database);

        int attemptId;
        var gradedAt = new DateTime(2026, 12, 30, 17, 0, 0, DateTimeKind.Utc);
        using (var context = database.CreateContext())
        {
            var attemptRepo = new EfAttemptPersistenceRepository(context);
            var gradingRepo = new EfGradingPersistenceRepository(context);

            attemptId = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;

            // 4 correct (Q1..Q4) + 1 wrong (Q5) -> 4/5 = 80.00%
            var selections = new List<SelectedAnswerInput>();
            for (var i = 0; i < questions.Count; i++)
            {
                var q = questions[i];
                var choice = i < 4
                    ? q.Choices.Single(c => c.IsCorrect)
                    : q.Choices.First(c => !c.IsCorrect);
                selections.Add(new SelectedAnswerInput(q.QuestionId, choice.ChoiceId));
            }

            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, attemptId, selections)).Succeeded);

            // Answers cannot be modified even while Submitted (before Grading)
            var submittedAnswerId = await context.Answers
                .Where(a => a.AttemptId == attemptId && a.QuestionId == questions[4].QuestionId)
                .Select(a => a.AnswerId)
                .SingleAsync();
            var correctChoiceQ5 = questions[4].Choices.Single(c => c.IsCorrect).ChoiceId;

            var submittedTamperEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE answers SET choice_id = {correctChoiceQ5} WHERE answer_id = {submittedAnswerId};"));
            Assert.Contains("LOCK_VIOLATION", submittedTamperEx.Message, StringComparison.Ordinal);

            // Q23: Grade atomically
            var gradeResult = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(attemptId, gradedAt);
            Assert.True(gradeResult.Succeeded);
            Assert.Equal(GradingPersistenceStatus.Graded, gradeResult.Status);
            Assert.NotNull(gradeResult.Snapshot);
            Assert.Equal(4, gradeResult.Snapshot.CorrectCount);
            Assert.Equal(5, gradeResult.Snapshot.TotalCount);
            Assert.Equal(80.00m, gradeResult.Snapshot.ScorePct);
            Assert.Equal(gradedAt, gradeResult.Snapshot.GradedAtUtc);

            // Retry-safe idempotency: second call returns AlreadyGraded with immutable original snapshot
            var retryResult = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(attemptId, gradedAt.AddMinutes(5));
            Assert.Equal(GradingPersistenceStatus.AlreadyGraded, retryResult.Status);
            Assert.NotNull(retryResult.Snapshot);
            Assert.Equal(80.00m, retryResult.Snapshot.ScorePct);
            Assert.Equal(gradedAt, retryResult.Snapshot.GradedAtUtc);

            // Q24: Revert Graded -> Submitted / In Progress blocked with STATE_INVALID
            var q24Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET status = {"Submitted"} WHERE attempt_id = {attemptId};"));
            Assert.Contains("STATE_INVALID", q24Ex.Message, StringComparison.Ordinal);

            // WEB-11 / SEC-09: Mutate Graded score/counts/timestamp/delete blocked with LOCK_VIOLATION
            var scoreTamperEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET score_pct = {100.0m}, correct_count = {5} WHERE attempt_id = {attemptId};"));
            Assert.Contains("LOCK_VIOLATION", scoreTamperEx.Message, StringComparison.Ordinal);

            var timestampTamperEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET graded_at = {"2027-01-01 00:00:00"} WHERE attempt_id = {attemptId};"));
            Assert.Contains("LOCK_VIOLATION", timestampTamperEx.Message, StringComparison.Ordinal);

            var deleteAttemptEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM attempts WHERE attempt_id = {attemptId};"));
            Assert.Contains("LOCK_VIOLATION", deleteAttemptEx.Message, StringComparison.Ordinal);

            // WEB-11 / SEC-09: Mutate or delete Answers of Graded attempt blocked with LOCK_VIOLATION
            var answerUpdateEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE answers SET choice_id = {correctChoiceQ5} WHERE answer_id = {submittedAnswerId};"));
            Assert.Contains("LOCK_VIOLATION", answerUpdateEx.Message, StringComparison.Ordinal);

            var answerDeleteEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM answers WHERE answer_id = {submittedAnswerId};"));
            Assert.Contains("LOCK_VIOLATION", answerDeleteEx.Message, StringComparison.Ordinal);
        }

        SqliteConnection.ClearAllPools();
        using var verifyContext = database.CreateContext();
        var reloaded = await verifyContext.Attempts.AsNoTracking().SingleAsync(a => a.AttemptId == attemptId);
        Assert.Equal(AttemptStatus.Graded, reloaded.Status);
        Assert.Equal(4, reloaded.CorrectCount);
        Assert.Equal(5, reloaded.TotalCount);
        Assert.Equal(80.00m, reloaded.ScorePct);
        Assert.Equal(gradedAt, reloaded.GradedAtUtc);
        Assert.Equal(5, await verifyContext.Answers.CountAsync(a => a.AttemptId == attemptId));
    }

    [Fact]
    public async Task ConcurrentDoubleGrade_AndPersistGradedScore_PreserveSingleImmutableOutcome()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, quiz, questions) = await SeedPublishedFiveQuestionQuizAsync(database);

        int attempt1Id;
        int attempt2Id;
        using (var context = database.CreateContext())
        {
            var attemptRepo = new EfAttemptPersistenceRepository(context);

            // Attempt 1: 5/5 = 100%
            attempt1Id = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;
            var allCorrect = questions
                .Select(q => new SelectedAnswerInput(q.QuestionId, q.Choices.Single(c => c.IsCorrect).ChoiceId))
                .ToList();
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, attempt1Id, allCorrect)).Succeeded);

            // Attempt 2: 3/5 = 60% via PersistGradedScoreAtomicallyAsync
            attempt2Id = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, attempt2Id, allCorrect.Take(3).ToList())).Succeeded);
        }

        // Concurrent double-grade attempt across two independent DbContexts
        var t1 = Task.Run(async () =>
        {
            using var ctx = database.CreateContext();
            var repo = new EfGradingPersistenceRepository(ctx);
            return await repo.GradeSubmittedAttemptAtomicallyAsync(attempt1Id);
        });

        var t2 = Task.Run(async () =>
        {
            using var ctx = database.CreateContext();
            var repo = new EfGradingPersistenceRepository(ctx);
            return await repo.GradeSubmittedAttemptAtomicallyAsync(attempt1Id);
        });

        var results = await Task.WhenAll(t1, t2);
        Assert.Equal(1, results.Count(r => r.Status == GradingPersistenceStatus.Graded));
        Assert.Equal(1, results.Count(r => r.Status == GradingPersistenceStatus.AlreadyGraded));
        Assert.All(results, r =>
        {
            Assert.NotNull(r.Snapshot);
            Assert.Equal(5, r.Snapshot!.CorrectCount);
            Assert.Equal(5, r.Snapshot.TotalCount);
            Assert.Equal(100.00m, r.Snapshot.ScorePct);
        });

        // Also verify PersistGradedScoreAtomicallyAsync + retry safety
        using (var ctx = database.CreateContext())
        {
            var repo = new EfGradingPersistenceRepository(ctx);
            var first = await repo.PersistGradedScoreAtomicallyAsync(attempt2Id, 3, 5, 60.0m);
            Assert.Equal(GradingPersistenceStatus.Graded, first.Status);
            Assert.Equal(60.00m, first.Snapshot!.ScorePct);

            var second = await repo.PersistGradedScoreAtomicallyAsync(attempt2Id, 5, 5, 100.0m);
            Assert.Equal(GradingPersistenceStatus.AlreadyGraded, second.Status);
            Assert.Equal(60.00m, second.Snapshot!.ScorePct);
        }
    }

    [Fact]
    public async Task AddGradedAttemptImmutabilityTriggersMigration_DownAndUpRoundtrip_CleansAndRestoresTriggers()
    {
        using var database = new SqliteTestDatabase();

        using (var context = database.CreateContext())
        {
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync("20261230152215_AddAttemptsAndAnswers");
        }

        const string triggerQuery =
            """
            SELECT COUNT(*) FROM sqlite_master
            WHERE type = 'trigger' AND name IN (
                'trg_attempt_lock_graded_update',
                'trg_attempt_lock_graded_delete',
                'trg_answer_lock_non_in_progress_insert',
                'trg_answer_lock_non_in_progress_update',
                'trg_answer_lock_non_in_progress_delete'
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
            Assert.Equal(5L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
        }
    }
}
