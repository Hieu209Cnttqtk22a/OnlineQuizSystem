using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OnlineQuiz.Application.Contracts.Student;
using OnlineQuiz.Application.Contracts.Teacher;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class TeacherClassResultsReadIntegrationTests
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

    private static async Task<(User TeacherA, User TeacherB, User Student1, User Student2, Quiz PublishedQuiz, Quiz EmptyPublishedQuiz, Quiz DraftQuiz, List<Question> Questions)>
        SeedFixtureAsync(SqliteTestDatabase database)
    {
        using var context = database.CreateContext();
        var hasher = new IdentityPasswordHasher();
        await new DatabaseSeeder(context, hasher).SeedUsersAsync("Demo@123");

        var teacherB = new User("teacher2", "Prof. Owen Grant", UserRole.Teacher, hasher.HashPassword("teacher2", "Demo@123"));
        context.Users.Add(teacherB);
        await context.SaveChangesAsync();

        var teacherA = await context.Users.SingleAsync(u => u.Username == "teacher1");
        var student1 = await context.Users.SingleAsync(u => u.Username == "student1");
        var student2 = await context.Users.SingleAsync(u => u.Username == "student2");

        var publishedQuiz = Quiz.CreateDraft(teacherA.UserId, "Week 1 Math Quiz");
        var emptyPublishedQuiz = Quiz.CreateDraft(teacherA.UserId, "No Attempts Yet Quiz");
        var draftQuiz = Quiz.CreateDraft(teacherA.UserId, "Q");
        context.Quizzes.AddRange(publishedQuiz, emptyPublishedQuiz, draftQuiz);
        await context.SaveChangesAsync();

        var qRepo = new EfQuestionChoiceRepository(context);
        var questions = new List<Question>();
        var keys = new[] { ChoiceLabel.B, ChoiceLabel.D, ChoiceLabel.A, ChoiceLabel.C, ChoiceLabel.D };
        for (var i = 0; i < keys.Length; i++)
        {
            var qNo = i + 1;
            var key = keys[i];
            questions.Add(await qRepo.AddQuestionWithChoicesAsync(
                teacherA.UserId,
                Question.CreateWithFourChoices(
                    publishedQuiz.QuizId,
                    qNo,
                    $"Math Q{qNo}",
                    [
                        Choice.Create(ChoiceLabel.A, "A", key == ChoiceLabel.A),
                        Choice.Create(ChoiceLabel.B, "B", key == ChoiceLabel.B),
                        Choice.Create(ChoiceLabel.C, "C", key == ChoiceLabel.C),
                        Choice.Create(ChoiceLabel.D, "D", key == ChoiceLabel.D)
                    ])));
        }

        await qRepo.AddQuestionWithChoicesAsync(
            teacherA.UserId,
            Question.CreateWithFourChoices(
                emptyPublishedQuiz.QuizId,
                1,
                "Empty Quiz Q1",
                [
                    Choice.Create(ChoiceLabel.A, "A", true),
                    Choice.Create(ChoiceLabel.B, "B", false),
                    Choice.Create(ChoiceLabel.C, "C", false),
                    Choice.Create(ChoiceLabel.D, "D", false)
                ]));

        var publisher = new EfQuizPublishPersistence(context);
        Assert.True((await publisher.PublishOwnedDraftAsync(teacherA.UserId, publishedQuiz.QuizId)).Succeeded);
        Assert.True((await publisher.PublishOwnedDraftAsync(teacherA.UserId, emptyPublishedQuiz.QuizId)).Succeeded);

        return (teacherA, teacherB, student1, student2, publishedQuiz, emptyPublishedQuiz, draftQuiz, questions);
    }

    private static List<SelectedAnswerInput> BuildSelections(List<Question> questions, int correctCount)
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
    public async Task Q26_GetOwnedPublishedQuizResultsAsync_ReturnsAllThreeGradedAttemptsAcrossTwoStudentsAndMatchesStudentView()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, student1, student2, publishedQuiz, _, _, questions) = await SeedFixtureAsync(database);

        var t1 = new DateTime(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc);
        var t2 = new DateTime(2026, 12, 30, 11, 0, 0, DateTimeKind.Utc);
        var t3 = new DateTime(2026, 12, 30, 12, 0, 0, DateTimeKind.Utc);

        int s1Attempt1Id;
        int s1Attempt2Id;
        int s2AttemptId;
        using (var context = database.CreateContext())
        {
            var attemptRepo = new EfAttemptPersistenceRepository(context);
            var gradingRepo = new EfGradingPersistenceRepository(context);

            // student1 Attempt 1: 4/5 = 80%
            s1Attempt1Id = (await attemptRepo.StartAttemptAsync(student1.UserId, publishedQuiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, s1Attempt1Id, BuildSelections(questions, 4), t1)).Succeeded);
            Assert.True((await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(s1Attempt1Id, t1)).Succeeded);

            // student1 Attempt 2: 5/5 = 100%
            s1Attempt2Id = (await attemptRepo.StartAttemptAsync(student1.UserId, publishedQuiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, s1Attempt2Id, BuildSelections(questions, 5), t2)).Succeeded);
            Assert.True((await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(s1Attempt2Id, t2)).Succeeded);

            // student2 Attempt 1: 3/5 = 60%
            s2AttemptId = (await attemptRepo.StartAttemptAsync(student2.UserId, publishedQuiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student2.UserId, s2AttemptId, BuildSelections(questions, 3), t3)).Succeeded);
            Assert.True((await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(s2AttemptId, t3)).Succeeded);

            // Add non-Graded attempts (Submitted + In Progress) that MUST be excluded
            var s1SubmittedId = (await attemptRepo.StartAttemptAsync(student1.UserId, publishedQuiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, s1SubmittedId, BuildSelections(questions, 1), t3)).Succeeded);
            await attemptRepo.StartAttemptAsync(student2.UserId, publishedQuiz.QuizId);
        }

        var interceptor = new SqlCaptureInterceptor();
        var options = new DbContextOptionsBuilder<QuizDbContext>()
            .UseSqlite(database.ConnectionString)
            .AddInterceptors(interceptor)
            .Options;

        using var readContext = new QuizDbContext(options);
        var teacherRepo = new EfTeacherResultsReadRepository(readContext);
        var studentRepo = new EfStudentResultReadRepository(readContext);

        var result = await teacherRepo.GetOwnedPublishedQuizResultsAsync(teacherA.UserId, publishedQuiz.QuizId);

        Assert.True(result.Succeeded);
        Assert.Equal(TeacherQuizResultsQueryStatus.Found, result.Status);
        Assert.Equal(publishedQuiz.QuizId, result.QuizId);
        Assert.Equal("Week 1 Math Quiz", result.QuizTitle);
        Assert.Equal(3, result.Attempts.Count);
        Assert.Equal(2, result.Attempts.Select(a => a.StudentUsername).Distinct().Count());

        // Newest-first ordering: student2 (60%), student1 #2 (100%), student1 #1 (80%)
        Assert.Equal(s2AttemptId, result.Attempts[0].AttemptId);
        Assert.Equal("student2", result.Attempts[0].StudentUsername);
        Assert.Equal(3, result.Attempts[0].CorrectCount);
        Assert.Equal(5, result.Attempts[0].TotalCount);
        Assert.Equal(60.00m, result.Attempts[0].ScorePct);

        Assert.Equal(s1Attempt2Id, result.Attempts[1].AttemptId);
        Assert.Equal("student1", result.Attempts[1].StudentUsername);
        Assert.Equal(100.00m, result.Attempts[1].ScorePct);

        Assert.Equal(s1Attempt1Id, result.Attempts[2].AttemptId);
        Assert.Equal("student1", result.Attempts[2].StudentUsername);
        Assert.Equal(80.00m, result.Attempts[2].ScorePct);

        // BR-RES-03: Identical scores between Student and Teacher projections via v_attempt_summary
        var student1History = await studentRepo.ListOwnedGradedHistoryAsync(student1.UserId);
        Assert.Equal(
            student1History.Select(h => (h.AttemptId, h.ScorePct)),
            result.Attempts.Where(a => a.StudentUsername == "student1").Select(a => (a.AttemptId, a.ScorePct)));

        // Verify query hits v_attempt_summary and never selects password_hash or is_correct
        Assert.Contains(interceptor.ExecutedCommands, sql => sql.Contains("v_attempt_summary", StringComparison.OrdinalIgnoreCase));
        Assert.All(interceptor.ExecutedCommands, sql =>
        {
            Assert.DoesNotContain("password_hash", sql, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain("is_correct", sql, StringComparison.OrdinalIgnoreCase);
        });
    }

    [Fact]
    public async Task Web13_Sec03_DeniesOtherTeacherStudentDraftAndMissingQuizzes_AndSupportsEmptyPublishedState()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, teacherB, student1, _, publishedQuiz, emptyPublishedQuiz, draftQuiz, _) =
            await SeedFixtureAsync(database);

        using var context = database.CreateContext();
        var teacherRepo = new EfTeacherResultsReadRepository(context);

        // WEB-13 / SEC-03: Teacher B cannot view Teacher A's quiz results (0 title/attempt leak)
        var crossTeacher = await teacherRepo.GetOwnedPublishedQuizResultsAsync(teacherB.UserId, publishedQuiz.QuizId);
        Assert.Equal(TeacherQuizResultsQueryStatus.Forbidden, crossTeacher.Status);
        Assert.False(crossTeacher.Succeeded);
        Assert.Null(crossTeacher.QuizTitle);
        Assert.Empty(crossTeacher.Attempts);

        // Student cannot query Teacher results repo
        var studentCall = await teacherRepo.GetOwnedPublishedQuizResultsAsync(student1.UserId, publishedQuiz.QuizId);
        Assert.Equal(TeacherQuizResultsQueryStatus.Forbidden, studentCall.Status);
        Assert.Empty(studentCall.Attempts);

        // Draft quiz denied
        var draftCall = await teacherRepo.GetOwnedPublishedQuizResultsAsync(teacherA.UserId, draftQuiz.QuizId);
        Assert.Equal(TeacherQuizResultsQueryStatus.QuizNotPublished, draftCall.Status);
        Assert.Empty(draftCall.Attempts);

        // Missing or non-positive quiz ID -> NotFound
        Assert.Equal(TeacherQuizResultsQueryStatus.NotFound, (await teacherRepo.GetOwnedPublishedQuizResultsAsync(teacherA.UserId, 99999)).Status);
        Assert.Equal(TeacherQuizResultsQueryStatus.NotFound, (await teacherRepo.GetOwnedPublishedQuizResultsAsync(teacherA.UserId, 0)).Status);

        // Own Published quiz with 0 Graded attempts -> Found with empty Attempts list
        var emptyResult = await teacherRepo.GetOwnedPublishedQuizResultsAsync(teacherA.UserId, emptyPublishedQuiz.QuizId);
        Assert.True(emptyResult.Succeeded);
        Assert.Equal("No Attempts Yet Quiz", emptyResult.QuizTitle);
        Assert.Empty(emptyResult.Attempts);
    }
}
