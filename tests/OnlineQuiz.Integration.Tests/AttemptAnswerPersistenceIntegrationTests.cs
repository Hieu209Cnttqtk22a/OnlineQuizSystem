using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OnlineQuiz.Application.Contracts.Student;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class AttemptAnswerPersistenceIntegrationTests
{
    private static async Task<(User Teacher, User Student1, User Student2, Quiz PublishedQuiz1, Quiz PublishedQuiz2, Quiz DraftQuiz, List<Question> Quiz1Questions, List<Question> Quiz2Questions)>
        SeedFixtureAsync(SqliteTestDatabase database)
    {
        using var context = database.CreateContext();
        await new DatabaseSeeder(context, new IdentityPasswordHasher()).SeedUsersAsync("Demo@123");

        var teacher = await context.Users.SingleAsync(u => u.Username == "teacher1");
        var student1 = await context.Users.SingleAsync(u => u.Username == "student1");
        var student2 = await context.Users.SingleAsync(u => u.Username == "student2");

        var quiz1 = Quiz.CreateDraft(teacher.UserId, "Week 1 Math Quiz");
        var quiz2 = Quiz.CreateDraft(teacher.UserId, "Secondary Published Quiz");
        var draftQuiz = Quiz.CreateDraft(teacher.UserId, "Unpublished Draft Quiz");
        context.Quizzes.AddRange(quiz1, quiz2, draftQuiz);
        await context.SaveChangesAsync();

        var qRepo = new EfQuestionChoiceRepository(context);
        var quiz1Questions = new List<Question>();
        for (var i = 1; i <= 5; i++)
        {
            var q = await qRepo.AddQuestionWithChoicesAsync(
                teacher.UserId,
                Question.CreateWithFourChoices(
                    quiz1.QuizId,
                    i,
                    $"Quiz 1 Question {i}",
                    [
                        Choice.Create(ChoiceLabel.A, "A", i == 3),
                        Choice.Create(ChoiceLabel.B, "B", i == 1),
                        Choice.Create(ChoiceLabel.C, "C", i == 4),
                        Choice.Create(ChoiceLabel.D, "D", i is 2 or 5)
                    ]));
            quiz1Questions.Add(q);
        }

        var quiz2Question = await qRepo.AddQuestionWithChoicesAsync(
            teacher.UserId,
            Question.CreateWithFourChoices(
                quiz2.QuizId,
                1,
                "Quiz 2 Question 1",
                [
                    Choice.Create(ChoiceLabel.A, "A2", true),
                    Choice.Create(ChoiceLabel.B, "B2", false),
                    Choice.Create(ChoiceLabel.C, "C2", false),
                    Choice.Create(ChoiceLabel.D, "D2", false)
                ]));

        var publisher = new EfQuizPublishPersistence(context);
        Assert.True((await publisher.PublishOwnedDraftAsync(teacher.UserId, quiz1.QuizId)).Succeeded);
        Assert.True((await publisher.PublishOwnedDraftAsync(teacher.UserId, quiz2.QuizId)).Succeeded);

        return (teacher, student1, student2, quiz1, quiz2, draftQuiz, quiz1Questions, [quiz2Question]);
    }

    [Fact]
    public async Task Q15_DraftQuizCannotBeAttempted_AndTeacherCannotStartAttempt()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, student1, _, publishedQuiz, _, draftQuiz, _, _) = await SeedFixtureAsync(database);

        using (var context = database.CreateContext())
        {
            var repo = new EfAttemptPersistenceRepository(context);

            // Draft quiz rejected by repository and SQLite trigger
            var draftResult = await repo.StartAttemptAsync(student1.UserId, draftQuiz.QuizId);
            Assert.Equal(AttemptStartStatus.QuizNotPublished, draftResult.Status);

            var draftTriggerEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO attempts (quiz_id, student_id, status) VALUES ({draftQuiz.QuizId}, {student1.UserId}, {"In Progress"});"));
            Assert.Contains("STATE_INVALID", draftTriggerEx.Message, StringComparison.Ordinal);

            // Teacher account rejected by repository and SQLite trigger
            var teacherResult = await repo.StartAttemptAsync(teacher.UserId, publishedQuiz.QuizId);
            Assert.Equal(AttemptStartStatus.Forbidden, teacherResult.Status);

            var teacherTriggerEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO attempts (quiz_id, student_id, status) VALUES ({publishedQuiz.QuizId}, {teacher.UserId}, {"In Progress"});"));
            Assert.Contains("AUTHZ_DENIED", teacherTriggerEx.Message, StringComparison.Ordinal);

            // Direct INSERT with Submitted/Graded status blocked
            var nonInProgressEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO attempts (quiz_id, student_id, status) VALUES ({publishedQuiz.QuizId}, {student1.UserId}, {"Graded"});"));
            Assert.Contains("STATE_INVALID", nonInProgressEx.Message, StringComparison.Ordinal);
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(0, await verifyContext.Attempts.CountAsync());
    }

    [Fact]
    public async Task Open04_DuplicateInProgressAttemptBlocked_WhileSubsequentAttemptAfterSubmitAllowed()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, _, publishedQuiz, _, _, quiz1Questions, _) = await SeedFixtureAsync(database);

        int firstAttemptId;
        using (var context = database.CreateContext())
        {
            var repo = new EfAttemptPersistenceRepository(context);
            var firstStart = await repo.StartAttemptAsync(student1.UserId, publishedQuiz.QuizId);
            Assert.True(firstStart.Succeeded);
            firstAttemptId = firstStart.AttemptId!.Value;

            // Second concurrent In Progress attempt blocked by repository
            var duplicateStart = await repo.StartAttemptAsync(student1.UserId, publishedQuiz.QuizId);
            Assert.Equal(AttemptStartStatus.InProgressAlreadyExists, duplicateStart.Status);
            Assert.Equal(firstAttemptId, duplicateStart.AttemptId);

            // Also blocked at SQLite partial unique index level
            var indexEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO attempts (quiz_id, student_id, status) VALUES ({publishedQuiz.QuizId}, {student1.UserId}, {"In Progress"});"));
            Assert.Contains("UNIQUE constraint failed", indexEx.Message, StringComparison.OrdinalIgnoreCase);

            // Submit first attempt -> starting a second attempt is now permitted (supports Q25 repeats)
            var submitResult = await repo.SubmitAnswersAtomicallyAsync(
                student1.UserId,
                firstAttemptId,
                [new SelectedAnswerInput(quiz1Questions[0].QuestionId, quiz1Questions[0].Choices.First().ChoiceId)]);
            Assert.True(submitResult.Succeeded);

            var secondStart = await repo.StartAttemptAsync(student1.UserId, publishedQuiz.QuizId);
            Assert.True(secondStart.Succeeded);
            Assert.NotEqual(firstAttemptId, secondStart.AttemptId);
        }
    }

    [Fact]
    public async Task Q21_Q22_AtomicFiveAnswerSubmitAndOneWayStatusTransitions()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, student2, publishedQuiz, _, _, quiz1Questions, _) = await SeedFixtureAsync(database);

        int attemptId;
        using (var context = database.CreateContext())
        {
            var repo = new EfAttemptPersistenceRepository(context);
            var started = await repo.StartAttemptAsync(student1.UserId, publishedQuiz.QuizId);
            attemptId = started.AttemptId!.Value;

            // Q21: Direct skip In Progress -> Graded blocked by SQLite trigger
            var skipEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET status = {"Graded"}, correct_count = {4}, total_count = {5}, score_pct = {80.0} WHERE attempt_id = {attemptId};"));
            Assert.Contains("STATE_INVALID", skipEx.Message, StringComparison.Ordinal);

            // Cross-student submit denied with 0 answers written
            var crossStudentSubmit = await repo.SubmitAnswersAtomicallyAsync(
                student2.UserId,
                attemptId,
                [new SelectedAnswerInput(quiz1Questions[0].QuestionId, quiz1Questions[0].Choices.First().ChoiceId)]);
            Assert.Equal(AttemptSubmitStatus.Forbidden, crossStudentSubmit.Status);

            // Q22: Atomic 5-answer submit transitions In Progress -> Submitted
            var fiveAnswers = quiz1Questions
                .Select(q => new SelectedAnswerInput(q.QuestionId, q.Choices.Single(c => c.Label == ChoiceLabel.B).ChoiceId))
                .ToList();
            var submitResult = await repo.SubmitAnswersAtomicallyAsync(student1.UserId, attemptId, fiveAnswers);
            Assert.True(submitResult.Succeeded);
            Assert.Equal(5, submitResult.AnswerCount);
            Assert.NotNull(submitResult.SubmittedAtUtc);

            // Double submit rejected cleanly
            var doubleSubmit = await repo.SubmitAnswersAtomicallyAsync(student1.UserId, attemptId, fiveAnswers);
            Assert.Equal(AttemptSubmitStatus.InvalidState, doubleSubmit.Status);

            // Revert Submitted -> In Progress blocked
            var revertSubmittedEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET status = {"In Progress"} WHERE attempt_id = {attemptId};"));
            Assert.Contains("STATE_INVALID", revertSubmittedEx.Message, StringComparison.Ordinal);

            // Valid Submitted -> Graded succeeds with NUMERIC score_pct check
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE attempts SET status = {"Graded"}, correct_count = {4}, total_count = {5}, score_pct = {80.0m} WHERE attempt_id = {attemptId};");

            // Revert Graded -> Submitted blocked
            var revertGradedEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET status = {"Submitted"} WHERE attempt_id = {attemptId};"));
            Assert.Contains("STATE_INVALID", revertGradedEx.Message, StringComparison.Ordinal);
        }

        using var verifyContext = database.CreateContext();
        var repoVerify = new EfAttemptPersistenceRepository(verifyContext);
        var loaded = await repoVerify.FindOwnedAttemptAsync(student1.UserId, attemptId);
        Assert.NotNull(loaded);
        Assert.Equal(AttemptStatus.Graded, loaded.Status);
        Assert.Equal(5, loaded.Answers.Count);
        Assert.Equal(80.0m, loaded.ScorePct);

        // Student2 cannot read Student1's attempt
        Assert.Null(await repoVerify.FindOwnedAttemptAsync(student2.UserId, attemptId));
    }

    [Fact]
    public async Task CrossEntityAnswersAndScoreCheckConstraints_RejectedByRepositoryAndTriggers()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, _, publishedQuiz1, _, _, quiz1Questions, quiz2Questions) = await SeedFixtureAsync(database);

        int attemptId;
        using (var context = database.CreateContext())
        {
            var repo = new EfAttemptPersistenceRepository(context);
            var started = await repo.StartAttemptAsync(student1.UserId, publishedQuiz1.QuizId);
            attemptId = started.AttemptId!.Value;

            var q1OfQuiz1 = quiz1Questions[0];
            var q2OfQuiz1 = quiz1Questions[1];
            var q1OfQuiz2 = quiz2Questions[0];

            // Choice belonging to Q2 paired with Q1 rejected by repo
            var wrongChoiceResult = await repo.SubmitAnswersAtomicallyAsync(
                student1.UserId,
                attemptId,
                [new SelectedAnswerInput(q1OfQuiz1.QuestionId, q2OfQuiz1.Choices.First().ChoiceId)]);
            Assert.Equal(AttemptSubmitStatus.InvalidAnswers, wrongChoiceResult.Status);

            // Question belonging to Quiz 2 rejected by repo
            var wrongQuizResult = await repo.SubmitAnswersAtomicallyAsync(
                student1.UserId,
                attemptId,
                [new SelectedAnswerInput(q1OfQuiz2.QuestionId, q1OfQuiz2.Choices.First().ChoiceId)]);
            Assert.Equal(AttemptSubmitStatus.InvalidAnswers, wrongQuizResult.Status);

            // Raw SQL cross-question choice rejected by trg_answer_belongs_to_consistency
            var rawWrongChoiceEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO answers (attempt_id, question_id, choice_id) VALUES ({attemptId}, {q1OfQuiz1.QuestionId}, {q2OfQuiz1.Choices.First().ChoiceId});"));
            Assert.Contains("CONSISTENCY_VIOLATION", rawWrongChoiceEx.Message, StringComparison.Ordinal);

            // Raw SQL cross-quiz question rejected by trg_answer_belongs_to_consistency
            var rawWrongQuizEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO answers (attempt_id, question_id, choice_id) VALUES ({attemptId}, {q1OfQuiz2.QuestionId}, {q1OfQuiz2.Choices.First().ChoiceId});"));
            Assert.Contains("CONSISTENCY_VIOLATION", rawWrongQuizEx.Message, StringComparison.Ordinal);

            // Duplicate (attempt_id, question_id) rejected by UNIQUE index
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO answers (attempt_id, question_id, choice_id) VALUES ({attemptId}, {q1OfQuiz1.QuestionId}, {q1OfQuiz1.Choices.First().ChoiceId});");
            var dupAnswerEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO answers (attempt_id, question_id, choice_id) VALUES ({attemptId}, {q1OfQuiz1.QuestionId}, {q1OfQuiz1.Choices.Last().ChoiceId});"));
            Assert.Contains("UNIQUE constraint failed", dupAnswerEx.Message, StringComparison.OrdinalIgnoreCase);

            // Invalid score_pct (>100 or <0) rejected by NUMERIC CHECK constraint
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE attempts SET status = {"Submitted"} WHERE attempt_id = {attemptId};");
            var overScoreEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET status = {"Graded"}, correct_count = {5}, total_count = {5}, score_pct = {100.01m} WHERE attempt_id = {attemptId};"));
            Assert.Contains("CHECK constraint failed", overScoreEx.Message, StringComparison.OrdinalIgnoreCase);

            var negativeScoreEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET status = {"Graded"}, correct_count = {0}, total_count = {5}, score_pct = {-0.01m} WHERE attempt_id = {attemptId};"));
            Assert.Contains("CHECK constraint failed", negativeScoreEx.Message, StringComparison.OrdinalIgnoreCase);
        }
    }

    [Fact]
    public async Task AddAttemptsAndAnswersMigration_DownAndUpRoundtrip_CleansAndRestoresSchemaAndTriggers()
    {
        using var database = new SqliteTestDatabase();

        using (var context = database.CreateContext())
        {
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync("20261230150940_AddPublishedQuizTriggers");
        }

        const string objectQuery =
            """
            SELECT COUNT(*) FROM sqlite_master
            WHERE name IN (
                'attempts',
                'answers',
                'idx_one_in_progress_attempt_per_student_quiz',
                'ux_answers_attempt_id_question_id',
                'trg_attempt_student_role_only',
                'trg_attempt_student_role_only_update',
                'trg_attempt_published_quiz_only',
                'trg_attempt_published_quiz_only_update',
                'trg_attempt_prevent_non_in_progress_insert',
                'trg_attempt_one_way_status',
                'trg_answer_belongs_to_consistency',
                'trg_answer_belongs_to_consistency_update'
            );
            """;

        await using (var connection = new SqliteConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = objectQuery;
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
            cmd.CommandText = objectQuery;
            Assert.Equal(12L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
        }
    }
}
