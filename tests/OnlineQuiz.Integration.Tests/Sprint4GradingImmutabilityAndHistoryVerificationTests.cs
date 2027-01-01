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

public sealed class Sprint4GradingImmutabilityAndHistoryVerificationTests
{
    private static async Task<(User Teacher, User Student1, User Student2, Quiz PublishedQuiz, List<Question> Questions)>
        SeedPublishedQuizAsync(SqliteTestDatabase database, string title, int questionCount)
    {
        using var context = database.CreateContext();
        await new DatabaseSeeder(context, new IdentityPasswordHasher()).SeedUsersAsync("Demo@123");

        var teacher = await context.Users.SingleAsync(u => u.Username == "teacher1");
        var student1 = await context.Users.SingleAsync(u => u.Username == "student1");
        var student2 = await context.Users.SingleAsync(u => u.Username == "student2");

        var quiz = Quiz.CreateDraft(teacher.UserId, title);
        context.Quizzes.Add(quiz);
        await context.SaveChangesAsync();

        var qRepo = new EfQuestionChoiceRepository(context);
        var questions = new List<Question>();
        var keyCycle = new[] { ChoiceLabel.B, ChoiceLabel.D, ChoiceLabel.A, ChoiceLabel.C, ChoiceLabel.D };
        for (var i = 0; i < questionCount; i++)
        {
            var qNo = i + 1;
            var key = keyCycle[i % keyCycle.Length];
            var q = await qRepo.AddQuestionWithChoicesAsync(
                teacher.UserId,
                Question.CreateWithFourChoices(
                    quiz.QuizId,
                    qNo,
                    $"{title} Q{qNo}",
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

    private static List<SelectedAnswerInput> BuildSelections(List<Question> questions, int correctCount, int totalAnswered)
    {
        var list = new List<SelectedAnswerInput>();
        for (var i = 0; i < totalAnswered && i < questions.Count; i++)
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
    public async Task Q23_Open02_Open08_GradingAccuracyPartialSubmitAndSqliteRoundParity()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, student1, student2, mathQuiz, mathQuestions) =
            await SeedPublishedQuizAsync(database, "Week 1 Math Quiz", questionCount: 5);

        using (var context = database.CreateContext())
        {
            var attemptRepo = new EfAttemptPersistenceRepository(context);
            var gradingRepo = new EfGradingPersistenceRepository(context);

            // 4/5 = 80.00%
            var a1 = (await attemptRepo.StartAttemptAsync(student1.UserId, mathQuiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, a1, BuildSelections(mathQuestions, 4, 5))).Succeeded);
            var g1 = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(a1);
            Assert.Equal(80.00m, g1.Snapshot!.ScorePct);

            // 5/5 = 100.00%
            var a2 = (await attemptRepo.StartAttemptAsync(student1.UserId, mathQuiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, a2, BuildSelections(mathQuestions, 5, 5))).Succeeded);
            var g2 = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(a2);
            Assert.Equal(100.00m, g2.Snapshot!.ScorePct);

            // 3/5 = 60.00%
            var a3 = (await attemptRepo.StartAttemptAsync(student2.UserId, mathQuiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student2.UserId, a3, BuildSelections(mathQuestions, 3, 5))).Succeeded);
            var g3 = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(a3);
            Assert.Equal(60.00m, g3.Snapshot!.ScorePct);

            // OPEN-02: Partial submit (2 answered, both correct, 3 unanswered) -> 2/5 = 40.00%
            var aPartial = (await attemptRepo.StartAttemptAsync(student2.UserId, mathQuiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student2.UserId, aPartial, BuildSelections(mathQuestions, 2, 2))).Succeeded);
            var gPartial = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(aPartial);
            Assert.Equal(2, gPartial.Snapshot!.CorrectCount);
            Assert.Equal(5, gPartial.Snapshot.TotalCount);
            Assert.Equal(40.00m, gPartial.Snapshot.ScorePct);

            // OPEN-02: 0 answered out of 5 -> 0/5 = 0.00%
            var aZero = (await attemptRepo.StartAttemptAsync(student2.UserId, mathQuiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student2.UserId, aZero, Array.Empty<SelectedAnswerInput>())).Succeeded);
            var gZero = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(aZero);
            Assert.Equal(0, gZero.Snapshot!.CorrectCount);
            Assert.Equal(5, gZero.Snapshot.TotalCount);
            Assert.Equal(0.00m, gZero.Snapshot.ScorePct);

            // OPEN-08: 3-question quiz -> 2/3 = 66.67%, 1/3 = 33.33% matching SQLite ROUND(..., 2)
            var threeQuiz = Quiz.CreateDraft(teacher.UserId, "Three Question Rounding Quiz");
            context.Quizzes.Add(threeQuiz);
            await context.SaveChangesAsync();

            var qRepo = new EfQuestionChoiceRepository(context);
            var threeQuestions = new List<Question>();
            for (var qNo = 1; qNo <= 3; qNo++)
            {
                threeQuestions.Add(await qRepo.AddQuestionWithChoicesAsync(
                    teacher.UserId,
                    Question.CreateWithFourChoices(
                        threeQuiz.QuizId,
                        qNo,
                        $"Rounding Q{qNo}",
                        [
                            Choice.Create(ChoiceLabel.A, "A", true),
                            Choice.Create(ChoiceLabel.B, "B", false),
                            Choice.Create(ChoiceLabel.C, "C", false),
                            Choice.Create(ChoiceLabel.D, "D", false)
                        ])));
            }

            Assert.True((await new EfQuizPublishPersistence(context).PublishOwnedDraftAsync(teacher.UserId, threeQuiz.QuizId)).Succeeded);

            var aTwoThirds = (await attemptRepo.StartAttemptAsync(student1.UserId, threeQuiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, aTwoThirds, BuildSelections(threeQuestions, 2, 3))).Succeeded);
            var gTwoThirds = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(aTwoThirds);
            Assert.Equal(66.67m, gTwoThirds.Snapshot!.ScorePct);

            var aOneThird = (await attemptRepo.StartAttemptAsync(student1.UserId, threeQuiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, aOneThird, BuildSelections(threeQuestions, 1, 3))).Succeeded);
            var gOneThird = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(aOneThird);
            Assert.Equal(33.33m, gOneThird.Snapshot!.ScorePct);
        }

        // Cross-check C# AwayFromZero 2dp against SQLite ROUND(correct * 100.0 / total, 2) across denominators
        await using var connection = new SqliteConnection(database.ConnectionString);
        await connection.OpenAsync();
        foreach (var total in new[] { 1, 3, 5, 6, 7, 8, 9, 11, 13 })
        {
            for (var correct = 0; correct <= total; correct++)
            {
                var csharpScore = Math.Round(correct * 100m / total, 2, MidpointRounding.AwayFromZero);

                await using var cmd = connection.CreateCommand();
                cmd.CommandText = "SELECT ROUND(CAST($c AS REAL) * 100.0 / CAST($t AS REAL), 2);";
                cmd.Parameters.AddWithValue("$c", correct);
                cmd.Parameters.AddWithValue("$t", total);
                var sqliteScore = Convert.ToDecimal(await cmd.ExecuteScalarAsync());

                Assert.Equal(sqliteScore, csharpScore);
            }
        }
    }

    [Fact]
    public async Task Q24_Web11_GradedAttemptAndAnswers_RemainImmutableAgainstAllMutations()
    {
        using var database = new SqliteTestDatabase();
        var (_, student1, _, quiz, questions) = await SeedPublishedQuizAsync(database, "Week 1 Math Quiz", questionCount: 5);

        int attemptId;
        var gradedAt = new DateTime(2026, 12, 30, 18, 0, 0, DateTimeKind.Utc);
        using (var context = database.CreateContext())
        {
            var attemptRepo = new EfAttemptPersistenceRepository(context);
            var gradingRepo = new EfGradingPersistenceRepository(context);

            attemptId = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, attemptId, BuildSelections(questions, 4, 5))).Succeeded);
            var graded = await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(attemptId, gradedAt);
            Assert.Equal(80.00m, graded.Snapshot!.ScorePct);

            // Q24: status downgrade blocked
            foreach (var badStatus in new[] { "Submitted", "In Progress" })
            {
                var ex = await Assert.ThrowsAsync<SqliteException>(() =>
                    context.Database.ExecuteSqlInterpolatedAsync(
                        $"UPDATE attempts SET status = {badStatus} WHERE attempt_id = {attemptId};"));
                Assert.Contains("STATE_INVALID", ex.Message, StringComparison.Ordinal);
            }

            // WEB-11: score/count/timestamp/delete & answer mutations blocked
            var scoreEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE attempts SET score_pct = {99.0m}, correct_count = {5} WHERE attempt_id = {attemptId};"));
            Assert.Contains("LOCK_VIOLATION", scoreEx.Message, StringComparison.Ordinal);

            var answerId = await context.Answers
                .Where(a => a.AttemptId == attemptId)
                .Select(a => a.AnswerId)
                .FirstAsync();
            var deleteAnswerEx = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"DELETE FROM answers WHERE answer_id = {answerId};"));
            Assert.Contains("LOCK_VIOLATION", deleteAnswerEx.Message, StringComparison.Ordinal);

            // Re-grade retry returns AlreadyGraded with original 80.00%
            var regrade = await gradingRepo.PersistGradedScoreAtomicallyAsync(attemptId, 5, 5, 100.0m, gradedAt.AddHours(1));
            Assert.Equal(GradingPersistenceStatus.AlreadyGraded, regrade.Status);
            Assert.Equal(80.00m, regrade.Snapshot!.ScorePct);
            Assert.Equal(gradedAt, regrade.Snapshot.GradedAtUtc);
        }

        SqliteConnection.ClearAllPools();
        using var verifyContext = database.CreateContext();
        var resultRepo = new EfStudentResultReadRepository(verifyContext);
        var result = await resultRepo.GetOwnedGradedAttemptResultAsync(student1.UserId, attemptId);
        Assert.NotNull(result);
        Assert.Equal(4, result.CorrectCount);
        Assert.Equal(5, result.TotalCount);
        Assert.Equal(80.00m, result.ScorePct);
        Assert.Equal(gradedAt, result.GradedAtUtc);
    }

    [Fact]
    public async Task Q25_Web07_Sec04_StudentHistoryNewestFirstAndStrictCrossStudentIsolation()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, student1, student2, quiz, questions) =
            await SeedPublishedQuizAsync(database, "Week 1 Math Quiz", questionCount: 5);

        int s1Attempt1Id;
        int s1Attempt2Id;
        int s2AttemptId;

        var t1 = new DateTime(2026, 12, 30, 9, 0, 0, DateTimeKind.Utc);
        var t2 = new DateTime(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc);
        var t3 = new DateTime(2026, 12, 30, 11, 0, 0, DateTimeKind.Utc);

        using (var context = database.CreateContext())
        {
            var attemptRepo = new EfAttemptPersistenceRepository(context);
            var gradingRepo = new EfGradingPersistenceRepository(context);

            // student1 Attempt 1: 4/5 = 80%
            s1Attempt1Id = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, s1Attempt1Id, BuildSelections(questions, 4, 5), t1)).Succeeded);
            Assert.True((await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(s1Attempt1Id, t1)).Succeeded);

            // student1 Attempt 2: 5/5 = 100%
            s1Attempt2Id = (await attemptRepo.StartAttemptAsync(student1.UserId, quiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student1.UserId, s1Attempt2Id, BuildSelections(questions, 5, 5), t2)).Succeeded);
            Assert.True((await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(s1Attempt2Id, t2)).Succeeded);

            // student2 Attempt 1: 3/5 = 60%
            s2AttemptId = (await attemptRepo.StartAttemptAsync(student2.UserId, quiz.QuizId)).AttemptId!.Value;
            Assert.True((await attemptRepo.SubmitAnswersAtomicallyAsync(student2.UserId, s2AttemptId, BuildSelections(questions, 3, 5), t3)).Succeeded);
            Assert.True((await gradingRepo.GradeSubmittedAttemptAtomicallyAsync(s2AttemptId, t3)).Succeeded);
        }

        SqliteConnection.ClearAllPools();
        using var verifyContext = database.CreateContext();
        var resultRepo = new EfStudentResultReadRepository(verifyContext);

        // Q25: student1 newest-first [100%, 80%]
        var s1History = await resultRepo.ListOwnedGradedHistoryAsync(student1.UserId);
        Assert.Equal(2, s1History.Count);
        Assert.Equal(s1Attempt2Id, s1History[0].AttemptId);
        Assert.Equal(100.00m, s1History[0].ScorePct);
        Assert.Equal(s1Attempt1Id, s1History[1].AttemptId);
        Assert.Equal(80.00m, s1History[1].ScorePct);
        Assert.DoesNotContain(s1History, h => h.AttemptId == s2AttemptId);

        // WEB-07 / SEC-04: Cross-student direct ID lookup denied
        Assert.Null(await resultRepo.GetOwnedGradedAttemptResultAsync(student1.UserId, s2AttemptId));
        Assert.Null(await resultRepo.GetOwnedGradedAttemptResultAsync(student2.UserId, s1Attempt1Id));
        Assert.Null(await resultRepo.GetOwnedGradedAttemptResultAsync(student2.UserId, s1Attempt2Id));

        // student2 sees only their own 60% attempt
        var s2History = await resultRepo.ListOwnedGradedHistoryAsync(student2.UserId);
        var s2Only = Assert.Single(s2History);
        Assert.Equal(s2AttemptId, s2Only.AttemptId);
        Assert.Equal(60.00m, s2Only.ScorePct);

        // Teacher cannot query student-scoped result repository
        Assert.Null(await resultRepo.GetOwnedGradedAttemptResultAsync(teacher.UserId, s1Attempt1Id));
        Assert.Empty(await resultRepo.ListOwnedGradedHistoryAsync(teacher.UserId));
    }
}
