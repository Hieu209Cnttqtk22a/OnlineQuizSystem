using System.Net;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Contracts.Student;
using OnlineQuiz.Application.Contracts.Teacher;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using OnlineQuiz.Integration.Tests.Web;
using OnlineQuizSystem.Web;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class FullE2eQ01ToQ26AndBackupRegressionTests
{
    [Fact]
    public async Task SeedDemoWorkflowAsync_MatchesExactReportSnapshotAndIsIdempotent()
    {
        using var database = new SqliteTestDatabase();

        DemoWorkflowSeedSummary firstRun;
        DemoWorkflowSeedSummary secondRun;
        using (var context = database.CreateContext())
        {
            var seeder = new DatabaseSeeder(context, new IdentityPasswordHasher());
            firstRun = await seeder.SeedDemoWorkflowAsync("Demo@123");
            secondRun = await seeder.SeedDemoWorkflowAsync("Demo@123");
        }

        Assert.True(firstRun.SeededFresh);
        Assert.Equal(3, firstRun.UsersCount);
        Assert.Equal(2, firstRun.QuizzesCount);
        Assert.Equal(6, firstRun.QuestionsCount);
        Assert.Equal(23, firstRun.ChoicesCount);
        Assert.Equal(3, firstRun.AttemptsCount);
        Assert.Equal(15, firstRun.AnswersCount);

        Assert.False(secondRun.SeededFresh);
        Assert.Equal(3, secondRun.UsersCount);
        Assert.Equal(2, secondRun.QuizzesCount);
        Assert.Equal(6, secondRun.QuestionsCount);
        Assert.Equal(23, secondRun.ChoicesCount);
        Assert.Equal(3, secondRun.AttemptsCount);
        Assert.Equal(15, secondRun.AnswersCount);

        SqliteConnection.ClearAllPools();
        using var verifyContext = database.CreateContext();
        var teacher = await verifyContext.Users.SingleAsync(u => u.Username == "teacher1");
        var student1 = await verifyContext.Users.SingleAsync(u => u.Username == "student1");
        var mathQuiz = await verifyContext.Quizzes.SingleAsync(q => q.Title == "Week 1 Math Quiz");
        var draftQ = await verifyContext.Quizzes.SingleAsync(q => q.Title == "Q");

        Assert.Equal(QuizStatus.Published, mathQuiz.Status);
        Assert.Equal(QuizStatus.Draft, draftQ.Status);

        var studentHistory = await new EfStudentResultReadRepository(verifyContext).ListOwnedGradedHistoryAsync(student1.UserId);
        Assert.Equal(new[] { 100.00m, 80.00m }, studentHistory.Select(h => h.ScorePct));

        var classResults = await new EfTeacherResultsReadRepository(verifyContext)
            .GetOwnedPublishedQuizResultsAsync(teacher.UserId, mathQuiz.QuizId);
        Assert.True(classResults.Succeeded);
        Assert.Equal(3, classResults.Attempts.Count);
        Assert.Equal(new[] { 60.00m, 100.00m, 80.00m }, classResults.Attempts.Select(a => a.ScorePct));
    }

    [Fact]
    public async Task Q01_To_Q26_CompleteEndToEndRegression_AllTwentySixAssertionsPassOnRealSqlite()
    {
        using var database = new SqliteTestDatabase();

        User teacher;
        User student1;
        User student2;
        int quiz1Id;
        int quiz2Id;
        int q1Id;

        using (var context = database.CreateContext())
        {
            var hasher = new IdentityPasswordHasher();
            var seeder = new DatabaseSeeder(context, hasher);

            // Q01: Seed Teacher + 2 Students
            Assert.Equal(3, await seeder.SeedUsersAsync("Demo@123"));
            teacher = await context.Users.SingleAsync(u => u.Username == "teacher1");
            student1 = await context.Users.SingleAsync(u => u.Username == "student1");
            student2 = await context.Users.SingleAsync(u => u.Username == "student2");

            // Q02: Duplicate username blocked
            context.Users.Add(new User("teacher1", "Dup", UserRole.Teacher, "hash"));
            await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            context.ChangeTracker.Clear();

            // Q03: Admin role rejected by CHECK
            await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlRawAsync(
                    "INSERT INTO users (username, password_hash, role, full_name) VALUES ('admin1', 'hash', 'Admin', 'Admin');"));

            // Q04: Student cannot create quiz (AUTHZ_DENIED, 0 writes)
            context.Quizzes.Add(Quiz.CreateDraft(student1.UserId, "Student Forged Quiz"));
            var q04Ex = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            Assert.Contains("AUTHZ_DENIED", q04Ex.InnerException?.Message ?? q04Ex.Message, StringComparison.Ordinal);
            context.ChangeTracker.Clear();
            Assert.Equal(0, await context.Quizzes.CountAsync());

            // Q05 & Q06: Teacher creates "Week 1 Math Quiz" and "Q" as Draft
            var quiz1 = Quiz.CreateDraft(teacher.UserId, "Week 1 Math Quiz");
            var quiz2 = Quiz.CreateDraft(teacher.UserId, "Q");
            context.Quizzes.AddRange(quiz1, quiz2);
            await context.SaveChangesAsync();
            quiz1Id = quiz1.QuizId;
            quiz2Id = quiz2.QuizId;

            // Q07 & Q08: Whitespace & empty title rejected by TRIM CHECK
            await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO quizzes (teacher_id, title, status) VALUES ({teacher.UserId}, {"   "}, {"Draft"});"));
            await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO quizzes (teacher_id, title, status) VALUES ({teacher.UserId}, {""}, {"Draft"});"));
        }

        // Q09: Fresh SQLite connection reload sees both Drafts
        SqliteConnection.ClearAllPools();
        using (var context = database.CreateContext())
        {
            var reloadedQuizzes = await context.Quizzes.AsNoTracking().OrderBy(q => q.QuizId).ToListAsync();
            Assert.Equal(new[] { "Week 1 Math Quiz", "Q" }, reloadedQuizzes.Select(q => q.Title));
            Assert.All(reloadedQuizzes, q => Assert.Equal(QuizStatus.Draft, q.Status));

            // Q10: 0-question Publish blocked (PUBLISH_INVALID)
            var publisher = new EfQuizPublishPersistence(context);
            var q10 = await publisher.PublishOwnedDraftAsync(teacher.UserId, quiz1Id);
            Assert.Equal(QuizPublishPersistenceStatus.InvalidQuiz, q10.Status);
            var q10SqlEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE quizzes SET status = {"Published"} WHERE quiz_id = {quiz1Id};"));
            Assert.Contains("PUBLISH_INVALID", q10SqlEx.Message, StringComparison.Ordinal);

            // Q11: Add 5 MCQs x 4 choices + 1 key each
            var qRepo = new EfQuestionChoiceRepository(context);
            var keys = new[] { ChoiceLabel.B, ChoiceLabel.D, ChoiceLabel.A, ChoiceLabel.C, ChoiceLabel.D };
            for (var i = 0; i < keys.Length; i++)
            {
                var qNo = i + 1;
                var key = keys[i];
                await qRepo.AddQuestionWithChoicesAsync(
                    teacher.UserId,
                    Question.CreateWithFourChoices(
                        quiz1Id,
                        qNo,
                        $"Question {qNo}",
                        [
                            Choice.Create(ChoiceLabel.A, $"Q{qNo}-A", key == ChoiceLabel.A),
                            Choice.Create(ChoiceLabel.B, $"Q{qNo}-B", key == ChoiceLabel.B),
                            Choice.Create(ChoiceLabel.C, $"Q{qNo}-C", key == ChoiceLabel.C),
                            Choice.Create(ChoiceLabel.D, $"Q{qNo}-D", key == ChoiceLabel.D)
                        ]));
            }

            Assert.Equal(5, await context.Questions.CountAsync(q => q.QuizId == quiz1Id));
            Assert.Equal(20, await context.Choices.CountAsync(c => c.Question!.QuizId == quiz1Id));
            Assert.Equal(5, await context.Choices.CountAsync(c => c.Question!.QuizId == quiz1Id && c.IsCorrect));

            q1Id = await context.Questions.Where(q => q.QuizId == quiz1Id && q.QuestionNo == 1).Select(q => q.QuestionId).SingleAsync();

            // Q12: Second correct key blocked by partial unique index
            var q12Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE choices SET is_correct = {1} WHERE question_id = {q1Id} AND label = {"A"};"));
            Assert.Contains("UNIQUE constraint failed", q12Ex.Message, StringComparison.OrdinalIgnoreCase);

            // Q13: Edit Draft question stem & choices persists cleanly
            var draftEditor = new EfDraftChoiceUpdateRepository(context);
            var q13 = await draftEditor.UpdateDraftQuestionChoicesAndKeyAsync(
                teacher.UserId,
                new DraftQuestionUpdateRequest(
                    q1Id,
                    "Revised Question 1 Stem",
                    [
                        new DraftChoiceUpdateInput(ChoiceLabel.A, "3"),
                        new DraftChoiceUpdateInput(ChoiceLabel.B, "4"),
                        new DraftChoiceUpdateInput(ChoiceLabel.C, "6"),
                        new DraftChoiceUpdateInput(ChoiceLabel.D, "9")
                    ],
                    ChoiceLabel.B));
            Assert.True(q13.Succeeded);
            Assert.Equal("Revised Question 1 Stem", (await context.Questions.AsNoTracking().SingleAsync(q => q.QuestionId == q1Id)).Stem);

            // Q14: Quiz 2 with <4 choices (3 choices) cannot be Published (PUBLISH_INVALID)
            var incompleteQuestion = Question.Create(quiz2Id, 1, "Incomplete 3-choice question");
            incompleteQuestion.AddChoice(Choice.Create(ChoiceLabel.A, "A", false));
            incompleteQuestion.AddChoice(Choice.Create(ChoiceLabel.B, "B", true));
            incompleteQuestion.AddChoice(Choice.Create(ChoiceLabel.C, "C", false));
            context.Questions.Add(incompleteQuestion);
            await context.SaveChangesAsync();

            Assert.Equal(QuizPublishPersistenceStatus.InvalidQuiz, (await publisher.PublishOwnedDraftAsync(teacher.UserId, quiz2Id)).Status);
            var q14Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE quizzes SET status = {"Published"} WHERE quiz_id = {quiz2Id};"));
            Assert.Contains("PUBLISH_INVALID", q14Ex.Message, StringComparison.Ordinal);

            // Q15: Draft Quiz 2 cannot be attempted (STATE_INVALID)
            var attemptRepo = new EfAttemptPersistenceRepository(context);
            Assert.Equal(AttemptStartStatus.QuizNotPublished, (await attemptRepo.StartAttemptAsync(student1.UserId, quiz2Id)).Status);
            var q15Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO attempts (quiz_id, student_id, status) VALUES ({quiz2Id}, {student1.UserId}, {"In Progress"});"));
            Assert.Contains("STATE_INVALID", q15Ex.Message, StringComparison.Ordinal);

            // Q16: Valid Quiz 1 publishes
            var q16 = await publisher.PublishOwnedDraftAsync(teacher.UserId, quiz1Id);
            Assert.True(q16.Succeeded);

            // Q17: Student catalog shows Published Quiz 1 only, hides Draft Quiz 2
            var studentReadRepo = new EfStudentQuizReadRepository(context);
            var catalog = await studentReadRepo.ListPublishedQuizzesAsync();
            Assert.Equal(quiz1Id, Assert.Single(catalog).QuizId);
            Assert.Null(await studentReadRepo.GetPublishedQuizDetailAsync(quiz2Id));

            // Q18, Q19, Q20: Published stem, key, and unpublish all blocked (LOCK_VIOLATION)
            var q18Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE questions SET stem = {"Blocked"} WHERE question_id = {q1Id};"));
            Assert.Contains("LOCK_VIOLATION", q18Ex.Message, StringComparison.Ordinal);

            var q19Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE choices SET is_correct = {0} WHERE question_id = {q1Id} AND label = {"B"};"));
            Assert.Contains("LOCK_VIOLATION", q19Ex.Message, StringComparison.Ordinal);

            var q20Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE quizzes SET status = {"Draft"} WHERE quiz_id = {quiz1Id};"));
            Assert.Contains("LOCK_VIOLATION", q20Ex.Message, StringComparison.Ordinal);

            // Load locked Quiz 1 questions for Student attempts
            var quiz1Questions = await context.Questions
                .AsNoTracking()
                .Include(q => q.Choices)
                .Where(q => q.QuizId == quiz1Id)
                .OrderBy(q => q.QuestionNo)
                .ToListAsync();

            static List<SelectedAnswerInput> SelectWithCorrect(List<Question> qs, int correct)
            {
                var list = new List<SelectedAnswerInput>(qs.Count);
                for (var idx = 0; idx < qs.Count; idx++)
                {
                    var ch = idx < correct ? qs[idx].Choices.Single(c => c.IsCorrect) : qs[idx].Choices.First(c => !c.IsCorrect);
                    list.Add(new SelectedAnswerInput(qs[idx].QuestionId, ch.ChoiceId));
                }

                return list;
            }

            var t1 = new DateTime(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc);
            var t2 = new DateTime(2026, 12, 30, 11, 0, 0, DateTimeKind.Utc);
            var t3 = new DateTime(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);

            // Q21: Attempt skip In Progress -> Graded blocked (STATE_INVALID)
            var attempt1Id = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz1Id, t1.AddMinutes(-5))).AttemptId!.Value;
            var q21Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET status = {"Graded"} WHERE attempt_id = {attempt1Id};"));
            Assert.Contains("STATE_INVALID", q21Ex.Message, StringComparison.Ordinal);

            // Q22: Submit 5 answers -> 5 answers, status Submitted
            var q22 = await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, attempt1Id, SelectWithCorrect(quiz1Questions, 4), t1);
            Assert.True(q22.Succeeded);
            Assert.Equal(5, q22.AnswerCount);

            // Q23: Grade 4/5 -> 80.00%, status Graded
            var gradingRepo = new EfGradingPersistenceRepository(context);
            var q23 = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(attempt1Id, t1);
            Assert.True(q23.Succeeded);
            Assert.Equal(80.00m, q23.Snapshot!.ScorePct);

            // Q24: Graded -> Submitted blocked (STATE_INVALID) + score tamper blocked (LOCK_VIOLATION)
            var q24Ex = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET status = {"Submitted"} WHERE attempt_id = {attempt1Id};"));
            Assert.Contains("STATE_INVALID", q24Ex.Message, StringComparison.Ordinal);

            var lockEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET score_pct = {100.0m} WHERE attempt_id = {attempt1Id};"));
            Assert.Contains("LOCK_VIOLATION", lockEx.Message, StringComparison.Ordinal);

            // Q25: student1 Attempt 2 (5/5 = 100%) -> newest-first [100%, 80%]
            var attempt2Id = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz1Id, t2.AddMinutes(-5))).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, attempt2Id, SelectWithCorrect(quiz1Questions, 5), t2)).Succeeded);
            Assert.Equal(100.00m, (await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(attempt2Id, t2)).Snapshot!.ScorePct);

            var studentHistory = await new EfStudentResultReadRepository(context).ListOwnedGradedHistoryAsync(student1.UserId);
            Assert.Equal(new[] { 100.00m, 80.00m }, studentHistory.Select(h => h.ScorePct));

            // Q26: student2 Attempt 1 (3/5 = 60%) -> Teacher class results show 3 attempts across 2 students
            var attempt3Id = (await attemptRepo.StartAttemptAsync(student2.UserId, quiz1Id, t3.AddMinutes(-5))).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student2.UserId, attempt3Id, SelectWithCorrect(quiz1Questions, 3), t3)).Succeeded);
            Assert.Equal(60.00m, (await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(attempt3Id, t3)).Snapshot!.ScorePct);

            var teacherResults = await new EfTeacherResultsReadRepository(context)
                .GetOwnedPublishedQuizResultsAsync(teacher.UserId, quiz1Id);
            Assert.True(teacherResults.Succeeded);
            Assert.Equal(3, teacherResults.Attempts.Count);
            Assert.Equal(2, teacherResults.Attempts.Select(a => a.StudentUsername).Distinct().Count());
            Assert.Equal(new[] { 60.00m, 100.00m, 80.00m }, teacherResults.Attempts.Select(a => a.ScorePct));
        }
    }

    [Fact]
    public async Task SqliteOnlineBackupAndRestore_Preserves100PercentRowParityIntegrityAndTriggers()
    {
        using var sourceDatabase = new SqliteTestDatabase();

        using (var context = sourceDatabase.CreateContext())
        {
            var summary = await new DatabaseSeeder(context, new IdentityPasswordHasher()).SeedDemoWorkflowAsync("Demo@123");
            Assert.Equal((3, 2, 6, 23, 3, 15), (summary.UsersCount, summary.QuizzesCount, summary.QuestionsCount, summary.ChoicesCount, summary.AttemptsCount, summary.AnswersCount));
        }

        var tempDir = Path.Combine(Path.GetTempPath(), "onlinequiz-backup-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(tempDir);

        try
        {
            var backupPath = Path.Combine(tempDir, "backup.db");
            var restoredPath = Path.Combine(tempDir, "restored.db");

            var backupConnStr = new SqliteConnectionStringBuilder { DataSource = backupPath, ForeignKeys = true, Pooling = false }.ConnectionString;
            var restoredConnStr = new SqliteConnectionStringBuilder { DataSource = restoredPath, ForeignKeys = true, Pooling = false }.ConnectionString;

            // Step 1: SQLite Online Backup API (source -> backup.db)
            await using (var sourceConn = new SqliteConnection(sourceDatabase.ConnectionString))
            await using (var backupConn = new SqliteConnection(backupConnStr))
            {
                await sourceConn.OpenAsync();
                await backupConn.OpenAsync();
                sourceConn.BackupDatabase(backupConn);
            }

            // Step 2: SQLite Online Backup API restore (backup.db -> restored.db)
            await using (var backupConn = new SqliteConnection(backupConnStr))
            await using (var restoredConn = new SqliteConnection(restoredConnStr))
            {
                await backupConn.OpenAsync();
                await restoredConn.OpenAsync();
                backupConn.BackupDatabase(restoredConn);
            }

            // Step 3: Verify PRAGMA integrity_check, foreign_key_check, 100% row parity, view, and triggers on restored DB
            await using (var verifyConn = new SqliteConnection(restoredConnStr))
            {
                await verifyConn.OpenAsync();

                await using (var integrityCmd = verifyConn.CreateCommand())
                {
                    integrityCmd.CommandText = "PRAGMA integrity_check;";
                    Assert.Equal("ok", Convert.ToString(await integrityCmd.ExecuteScalarAsync()));
                }

                await using (var fkCmd = verifyConn.CreateCommand())
                {
                    fkCmd.CommandText = "PRAGMA foreign_key_check;";
                    await using var reader = await fkCmd.ExecuteReaderAsync();
                    Assert.False(await reader.ReadAsync());
                }
            }

            var restoredOptions = new DbContextOptionsBuilder<QuizDbContext>()
                .UseSqlite(restoredConnStr)
                .Options;

            using var restoredContext = new QuizDbContext(restoredOptions);
            Assert.Equal(3, await restoredContext.Users.CountAsync());
            Assert.Equal(2, await restoredContext.Quizzes.CountAsync());
            Assert.Equal(6, await restoredContext.Questions.CountAsync());
            Assert.Equal(23, await restoredContext.Choices.CountAsync());
            Assert.Equal(3, await restoredContext.Attempts.CountAsync());
            Assert.Equal(15, await restoredContext.Answers.CountAsync());
            Assert.Equal(3, await restoredContext.AttemptSummaries.CountAsync());

            var restoredScores = await restoredContext.AttemptSummaries
                .AsNoTracking()
                .OrderByDescending(r => r.GradedAtUtc)
                .ThenByDescending(r => r.AttemptId)
                .Select(r => r.ScorePct)
                .ToListAsync();
            Assert.Equal(new decimal?[] { 60.00m, 100.00m, 80.00m }, restoredScores);

            // Triggers remain active on restored DB
            var publishedQuizId = await restoredContext.Quizzes
                .Where(q => q.Status == QuizStatus.Published)
                .Select(q => q.QuizId)
                .SingleAsync();
            var triggerEx = await Assert.ThrowsAsync<SqliteException>(() =>
                restoredContext.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE quizzes SET status = {"Draft"} WHERE quiz_id = {publishedQuizId};"));
            Assert.Contains("LOCK_VIOLATION", triggerEx.Message, StringComparison.Ordinal);
        }
        finally
        {
            SqliteConnection.ClearAllPools();
            if (Directory.Exists(tempDir))
            {
                Directory.Delete(tempDir, recursive: true);
            }
        }
    }

    [Fact]
    public async Task WebHttpAuthRbacCsrfSmokeRegression_AndDiRegistrationCheck()
    {
        using var factory = new QuizWebApplicationFactory();

        // Verify all repositories/guards resolve from real Web DI container and demo seeder runs idempotently
        using (var scope = factory.Services.CreateScope())
        {
            var sp = scope.ServiceProvider;
            Assert.NotNull(sp.GetRequiredService<ITeacherQuizOwnershipGuard>());
            Assert.NotNull(sp.GetRequiredService<IQuestionChoiceRepository>());
            Assert.NotNull(sp.GetRequiredService<IQuizPublishPersistence>());
            Assert.NotNull(sp.GetRequiredService<IStudentQuizReadRepository>());
            Assert.NotNull(sp.GetRequiredService<IAttemptPersistenceRepository>());
            Assert.NotNull(sp.GetRequiredService<ISubmittedAttemptGradingSource>());
            Assert.NotNull(sp.GetRequiredService<IGradingPersistenceRepository>());
            Assert.NotNull(sp.GetRequiredService<IStudentResultReadRepository>());
            Assert.NotNull(sp.GetRequiredService<IDraftChoiceUpdateRepository>());
            Assert.NotNull(sp.GetRequiredService<ITeacherResultsReadRepository>());

            var seeder = sp.GetRequiredService<DatabaseSeeder>();
            var seeded = await seeder.SeedDemoWorkflowAsync(QuizWebApplicationFactory.DemoPassword);
            Assert.True(seeded.SeededFresh);
            Assert.Equal(2, seeded.QuizzesCount);
            Assert.Equal(3, seeded.AttemptsCount);

            var secondSeed = await seeder.SeedDemoWorkflowAsync(QuizWebApplicationFactory.DemoPassword);
            Assert.False(secondSeed.SeededFresh);
            Assert.Equal(2, secondSeed.QuizzesCount);
        }

        // Anonymous challenged to Login
        using var anonClient = factory.CreateNoCookieClient();
        var anonTeacher = await anonClient.GetAsync("/Teacher/Quizzes");
        Assert.Equal(HttpStatusCode.Redirect, anonTeacher.StatusCode);
        Assert.StartsWith("/Account/Login", anonTeacher.Headers.Location?.PathAndQuery ?? anonTeacher.Headers.Location?.OriginalString ?? string.Empty);

        // Tampered cookie challenged to Login
        using var tamperedClient = factory.CreateCookieClient();
        tamperedClient.DefaultRequestHeaders.Add("Cookie", $"{QuizAuthDefaults.CookieName}=forged-cookie");
        var tamperedResp = await tamperedClient.GetAsync("/Teacher/Quizzes");
        Assert.Equal(HttpStatusCode.Redirect, tamperedResp.StatusCode);
        Assert.StartsWith("/Account/Login", tamperedResp.Headers.Location?.PathAndQuery ?? tamperedResp.Headers.Location?.OriginalString ?? string.Empty);

        // Teacher sign-in + Teacher GET 200 + Student route denied + Missing CSRF rejected
        using var teacherClient = factory.CreateCookieClient();
        var teacherSignIn = await teacherClient.PostAsync("/__test/signin", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["username"] = "teacher1",
            ["password"] = QuizWebApplicationFactory.DemoPassword
        }));
        Assert.Equal(HttpStatusCode.NoContent, teacherSignIn.StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await teacherClient.GetAsync("/Teacher/Quizzes")).StatusCode);

        var teacherNoCsrf = await teacherClient.PostAsync("/Teacher/Quizzes/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Title"] = "Missing CSRF"
        }));
        Assert.Equal(HttpStatusCode.BadRequest, teacherNoCsrf.StatusCode);

        // Student sign-in + direct POST to Teacher Create -> 403 Forbidden + 0 DB writes
        using var studentClient = factory.CreateCookieClient();
        var studentSignIn = await studentClient.PostAsync("/__test/signin", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["username"] = "student1",
            ["password"] = QuizWebApplicationFactory.DemoPassword
        }));
        Assert.Equal(HttpStatusCode.NoContent, studentSignIn.StatusCode);

        var studentPostTeacher = await studentClient.PostAsync("/Teacher/Quizzes/Create", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Title"] = "Student Bypass"
        }));
        Assert.Equal(HttpStatusCode.Forbidden, studentPostTeacher.StatusCode);

        using var verifyScope = factory.Services.CreateScope();
        var db = verifyScope.ServiceProvider.GetRequiredService<QuizDbContext>();
        Assert.Equal(2, await db.Quizzes.CountAsync());
    }
}
