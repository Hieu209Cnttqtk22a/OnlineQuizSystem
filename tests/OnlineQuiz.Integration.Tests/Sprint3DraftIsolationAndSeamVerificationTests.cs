using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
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

public sealed class Sprint3DraftIsolationAndSeamVerificationTests
{
    private static async Task<(User Teacher, User Student1, User Student2, Quiz PublishedQuiz, Quiz DraftQuiz, List<Question> PublishedQuestions)>
        SeedFiveQuestionFixtureAsync(SqliteTestDatabase database)
    {
        using var context = database.CreateContext();
        await new DatabaseSeeder(context, new IdentityPasswordHasher()).SeedUsersAsync("Demo@123");

        var teacher = await context.Users.SingleAsync(u => u.Username == "teacher1");
        var student1 = await context.Users.SingleAsync(u => u.Username == "student1");
        var student2 = await context.Users.SingleAsync(u => u.Username == "student2");

        var publishedQuiz = Quiz.CreateDraft(teacher.UserId, "Week 1 Math Quiz");
        var draftQuiz = Quiz.CreateDraft(teacher.UserId, "Q");
        context.Quizzes.AddRange(publishedQuiz, draftQuiz);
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
                    publishedQuiz.QuizId,
                    qNo,
                    $"Week 1 Math Question {qNo}",
                    [
                        Choice.Create(ChoiceLabel.A, $"Q{qNo}-A", key == ChoiceLabel.A),
                        Choice.Create(ChoiceLabel.B, $"Q{qNo}-B", key == ChoiceLabel.B),
                        Choice.Create(ChoiceLabel.C, $"Q{qNo}-C", key == ChoiceLabel.C),
                        Choice.Create(ChoiceLabel.D, $"Q{qNo}-D", key == ChoiceLabel.D)
                    ]));
            questions.Add(q);
        }

        var publisher = new EfQuizPublishPersistence(context);
        Assert.True((await publisher.PublishOwnedDraftAsync(teacher.UserId, publishedQuiz.QuizId)).Succeeded);

        return (teacher, student1, student2, publishedQuiz, draftQuiz, questions);
    }

    [Fact]
    public async Task Q15_Q17_DraftIsolation_ExcludesDraftFromBrowseDetailAndAttemptStart()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, _, publishedQuiz, draftQuiz, _) = await SeedFiveQuestionFixtureAsync(database);

        using var context = database.CreateContext();
        var readRepo = new EfStudentQuizReadRepository(context);
        var attemptRepo = new EfAttemptPersistenceRepository(context);

        var catalog = await readRepo.ListPublishedQuizzesAsync();
        var visible = Assert.Single(catalog);
        Assert.Equal(publishedQuiz.QuizId, visible.QuizId);
        Assert.DoesNotContain(catalog, q => q.QuizId == draftQuiz.QuizId);

        Assert.Null(await readRepo.GetPublishedQuizDetailAsync(draftQuiz.QuizId));

        var startDraft = await attemptRepo.StartAttemptAsync(student1.UserId, draftQuiz.QuizId);
        Assert.Equal(AttemptStartStatus.QuizNotPublished, startDraft.Status);

        var triggerEx = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO attempts (quiz_id, student_id, status) VALUES ({draftQuiz.QuizId}, {student1.UserId}, {"In Progress"});"));
        Assert.Contains("STATE_INVALID", triggerEx.Message, StringComparison.Ordinal);
        Assert.Equal(0, await context.Attempts.CountAsync());
    }

    [Fact]
    public async Task Q21_OneWayAttemptStatus_BlocksSkippingAndReversing()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, _, publishedQuiz, _, questions) = await SeedFiveQuestionFixtureAsync(database);

        using var context = database.CreateContext();
        var attemptRepo = new EfAttemptPersistenceRepository(context);
        var started = await attemptRepo.StartAttemptAsync(student1.UserId, publishedQuiz.QuizId);
        var attemptId = started.AttemptId!.Value;

        var skipEx = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE attempts SET status = {"Graded"} WHERE attempt_id = {attemptId};"));
        Assert.Contains("STATE_INVALID", skipEx.Message, StringComparison.Ordinal);

        Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(
            student1.UserId,
            attemptId,
            [new SelectedAnswerInput(questions[0].QuestionId, questions[0].Choices.First().ChoiceId)])).Succeeded);

        var backToInProgressEx = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE attempts SET status = {"In Progress"} WHERE attempt_id = {attemptId};"));
        Assert.Contains("STATE_INVALID", backToInProgressEx.Message, StringComparison.Ordinal);

        await context.Database.ExecuteSqlInterpolatedAsync(
            $"UPDATE attempts SET status = {"Graded"}, correct_count = {1}, total_count = {5}, score_pct = {20.0m} WHERE attempt_id = {attemptId};");

        foreach (var forbiddenStatus in new[] { "Submitted", "In Progress" })
        {
            var reverseEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET status = {forbiddenStatus} WHERE attempt_id = {attemptId};"));
            Assert.Contains("STATE_INVALID", reverseEx.Message, StringComparison.Ordinal);
        }
    }

    [Fact]
    public async Task Q22_Open02_AtomicFiveAnswerAndPartialSubmit_PlusMidWriteRollback()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, student2, publishedQuiz, _, questions) = await SeedFiveQuestionFixtureAsync(database);

        // 1) Full 5-answer atomic submit (Q22)
        int fullAttemptId;
        using (var context = database.CreateContext())
        {
            var repo = new EfAttemptPersistenceRepository(context);
            fullAttemptId = (await repo.StartAttemptAsync(student1.UserId, publishedQuiz.QuizId)).AttemptId!.Value;

            var fiveSelections = questions
                .Select(q => new SelectedAnswerInput(q.QuestionId, q.Choices.Single(c => c.Label == ChoiceLabel.A).ChoiceId))
                .ToList();

            var submit = await repo.SubmitAnswersAtomicallyAsync(student1.UserId, fullAttemptId, fiveSelections);
            Assert.True(submit.Succeeded);
            Assert.Equal(5, submit.AnswerCount);
        }

        SqliteConnection.ClearAllPools();

        using (var freshContext = database.CreateContext())
        {
            var repo = new EfAttemptPersistenceRepository(freshContext);
            var reloaded = await repo.FindOwnedAttemptAsync(student1.UserId, fullAttemptId);
            Assert.NotNull(reloaded);
            Assert.Equal(AttemptStatus.Submitted, reloaded.Status);
            Assert.Equal(5, reloaded.Answers.Count);
            Assert.NotNull(reloaded.SubmittedAtUtc);
        }

        // 2) Partial-answer submit (OPEN-02: 3 of 5 answered; unanswered allowed)
        int partialAttemptId;
        using (var context = database.CreateContext())
        {
            var repo = new EfAttemptPersistenceRepository(context);
            partialAttemptId = (await repo.StartAttemptAsync(student1.UserId, publishedQuiz.QuizId)).AttemptId!.Value;

            var threeSelections = questions.Take(3)
                .Select(q => new SelectedAnswerInput(q.QuestionId, q.Choices.Single(c => c.IsCorrect).ChoiceId))
                .ToList();

            var submit = await repo.SubmitAnswersAtomicallyAsync(student1.UserId, partialAttemptId, threeSelections);
            Assert.True(submit.Succeeded);
            Assert.Equal(3, submit.AnswerCount);

            var seamSource = new EfSubmittedAttemptGradingSource(context);
            var seamPayload = await seamSource.GetSubmittedAttemptForGradingAsync(partialAttemptId);
            Assert.NotNull(seamPayload);
            Assert.Equal(5, seamPayload.TotalQuizQuestionCount);
            Assert.Equal(3, seamPayload.Answers.Count);
        }

        // 3) Atomic rollback on mid-write failure leaves 0 partial answers and preserves In Progress status
        int rollbackAttemptId;
        using (var context = database.CreateContext())
        {
            var repo = new EfAttemptPersistenceRepository(context);
            rollbackAttemptId = (await repo.StartAttemptAsync(student2.UserId, publishedQuiz.QuizId)).AttemptId!.Value;

            await context.Database.ExecuteSqlRawAsync(
                """
                CREATE TRIGGER trg_test_fail_third_answer
                BEFORE INSERT ON answers
                FOR EACH ROW
                WHEN (SELECT COUNT(*) FROM answers WHERE attempt_id = NEW.attempt_id) >= 2
                BEGIN
                    SELECT RAISE(ABORT, 'SIMULATED_ANSWER_WRITE_FAILURE');
                END;
                """);

            var fiveSelections = questions
                .Select(q => new SelectedAnswerInput(q.QuestionId, q.Choices.First().ChoiceId))
                .ToList();

            var ex = await Assert.ThrowsAsync<DbUpdateException>(() =>
                repo.SubmitAnswersAtomicallyAsync(student2.UserId, rollbackAttemptId, fiveSelections));
            Assert.Contains("SIMULATED_ANSWER_WRITE_FAILURE", ex.InnerException?.Message ?? ex.Message, StringComparison.Ordinal);
        }

        using (var verifyContext = database.CreateContext())
        {
            var attempt = await verifyContext.Attempts.AsNoTracking().SingleAsync(a => a.AttemptId == rollbackAttemptId);
            Assert.Equal(AttemptStatus.InProgress, attempt.Status);
            Assert.Null(attempt.SubmittedAtUtc);
            Assert.Equal(0, await verifyContext.Answers.CountAsync(a => a.AttemptId == rollbackAttemptId));
        }
    }

    [Fact]
    public async Task Web09_DoubleSubmitGuard_AndCrossStudentIsolation()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, student2, publishedQuiz, _, questions) = await SeedFiveQuestionFixtureAsync(database);

        using var context = database.CreateContext();
        var repo = new EfAttemptPersistenceRepository(context);

        var attemptId = (await repo.StartAttemptAsync(student1.UserId, publishedQuiz.QuizId)).AttemptId!.Value;
        var selections = questions
            .Select(q => new SelectedAnswerInput(q.QuestionId, q.Choices.Single(c => c.Label == ChoiceLabel.B).ChoiceId))
            .ToList();

        // Cross-student submit attempt is forbidden and leaves 0 answers
        var crossSubmit = await repo.SubmitAnswersAtomicallyAsync(student2.UserId, attemptId, selections);
        Assert.Equal(AttemptSubmitStatus.Forbidden, crossSubmit.Status);
        Assert.Equal(0, await context.Answers.CountAsync(a => a.AttemptId == attemptId));
        Assert.Null(await repo.FindOwnedAttemptAsync(student2.UserId, attemptId));

        // First legitimate submit succeeds
        var firstTime = new DateTime(2026, 12, 30, 16, 0, 0, DateTimeKind.Utc);
        var firstSubmit = await repo.SubmitAnswersAtomicallyAsync(student1.UserId, attemptId, selections, firstTime);
        Assert.True(firstSubmit.Succeeded);
        Assert.Equal(firstTime, firstSubmit.SubmittedAtUtc);

        // Repeat submit (double-click / race) rejected cleanly with zero mutation
        var secondSubmit = await repo.SubmitAnswersAtomicallyAsync(
            student1.UserId,
            attemptId,
            selections,
            firstTime.AddMinutes(1));
        Assert.Equal(AttemptSubmitStatus.InvalidState, secondSubmit.Status);

        var persisted = await repo.FindOwnedAttemptAsync(student1.UserId, attemptId);
        Assert.NotNull(persisted);
        Assert.Equal(AttemptStatus.Submitted, persisted.Status);
        Assert.Equal(firstTime, persisted.SubmittedAtUtc);
        Assert.Equal(5, persisted.Answers.Count);
    }

    [Fact]
    public async Task Web15_Adr005_Sprint3ToSprint4SeamContract_FeedsStubGraderDeterministicallyWithoutGradingDb()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, _, publishedQuiz, _, questions) = await SeedFiveQuestionFixtureAsync(database);

        int attemptId;
        var submittedAt = new DateTime(2026, 12, 30, 16, 30, 0, DateTimeKind.Utc);
        using (var context = database.CreateContext())
        {
            var repo = new EfAttemptPersistenceRepository(context);
            var seamSource = new EfSubmittedAttemptGradingSource(context);

            attemptId = (await repo.StartAttemptAsync(student1.UserId, publishedQuiz.QuizId)).AttemptId!.Value;

            // Seam refuses In Progress attempts
            Assert.Null(await seamSource.GetSubmittedAttemptForGradingAsync(attemptId));
            Assert.Null(await seamSource.GetSubmittedAttemptForGradingAsync(0));
            Assert.Null(await seamSource.GetSubmittedAttemptForGradingAsync(99999));

            // Select 4 correct answers (Q1..Q4) + 1 wrong answer (Q5) -> expected 4/5 = 80.00%
            var selections = new List<SelectedAnswerInput>();
            for (var i = 0; i < questions.Count; i++)
            {
                var q = questions[i];
                var choice = i < 4
                    ? q.Choices.Single(c => c.IsCorrect)
                    : q.Choices.First(c => !c.IsCorrect);
                selections.Add(new SelectedAnswerInput(q.QuestionId, choice.ChoiceId));
            }

            var submitted = await repo.SubmitAnswersAtomicallyAsync(student1.UserId, attemptId, selections, submittedAt);
            Assert.True(submitted.Succeeded);
        }

        // Consume seam contract on a fresh connection and run S3 stub grader verification
        SqliteConnection.ClearAllPools();
        using var seamContext = database.CreateContext();
        var freshSeamSource = new EfSubmittedAttemptGradingSource(seamContext);
        SubmittedAttemptGradingPayload? payload = await freshSeamSource.GetSubmittedAttemptForGradingAsync(attemptId);

        Assert.NotNull(payload);
        Assert.Equal(attemptId, payload.AttemptId);
        Assert.Equal(publishedQuiz.QuizId, payload.QuizId);
        Assert.Equal(student1.UserId, payload.StudentId);
        Assert.Equal(5, payload.TotalQuizQuestionCount);
        Assert.Equal(submittedAt, payload.SubmittedAtUtc);
        Assert.Equal(5, payload.Answers.Count);

        // Stubbed S4 grading check (ADR-005 / OPEN-08): computes score from locked keys without mutating S3 DB status
        var correctChoiceIds = (await seamContext.Choices
            .AsNoTracking()
            .Where(c => c.Question != null && c.Question.QuizId == payload.QuizId && c.IsCorrect)
            .Select(c => new { c.QuestionId, c.ChoiceId })
            .ToListAsync())
            .ToDictionary(x => x.QuestionId, x => x.ChoiceId);

        var stubCorrectCount = payload.Answers.Count(a =>
            correctChoiceIds.TryGetValue(a.QuestionId, out var keyChoiceId) && keyChoiceId == a.ChoiceId);
        var stubScorePct = Math.Round(
            stubCorrectCount * 100m / payload.TotalQuizQuestionCount,
            2,
            MidpointRounding.AwayFromZero);

        Assert.Equal(4, stubCorrectCount);
        Assert.Equal(80.00m, stubScorePct);

        // S3 boundary check: attempt stays Submitted (no fake Graded mutation in S3)
        var attemptRow = await seamContext.Attempts.AsNoTracking().SingleAsync(a => a.AttemptId == attemptId);
        Assert.Equal(AttemptStatus.Submitted, attemptRow.Status);
        Assert.Null(attemptRow.ScorePct);
        Assert.Null(attemptRow.GradedAtUtc);
    }
}
