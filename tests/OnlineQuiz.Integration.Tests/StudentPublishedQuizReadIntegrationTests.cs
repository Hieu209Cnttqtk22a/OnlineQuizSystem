using System.Data.Common;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class StudentPublishedQuizReadIntegrationTests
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

    private static async Task<(User Teacher, Quiz PublishedQuiz, Quiz IncompleteDraft, Quiz EmptyDraft)> SeedQuizzesAsync(
        SqliteTestDatabase database)
    {
        using var context = database.CreateContext();
        await new DatabaseSeeder(context, new IdentityPasswordHasher()).SeedUsersAsync("Demo@123");
        var teacher = await context.Users.SingleAsync(u => u.Username == "teacher1");

        var publishedQuiz = Quiz.CreateDraft(teacher.UserId, "Week 1 Math Quiz");
        var incompleteDraft = Quiz.CreateDraft(teacher.UserId, "Q");
        var emptyDraft = Quiz.CreateDraft(teacher.UserId, "Hidden Empty Draft");
        context.Quizzes.AddRange(publishedQuiz, incompleteDraft, emptyDraft);
        await context.SaveChangesAsync();

        var questionRepo = new EfQuestionChoiceRepository(context);
        for (var qNo = 1; qNo <= 5; qNo++)
        {
            var question = Question.CreateWithFourChoices(
                publishedQuiz.QuizId,
                qNo,
                $"Math Question {qNo}",
                [
                    Choice.Create(ChoiceLabel.A, $"Q{qNo} Option A", qNo == 3),
                    Choice.Create(ChoiceLabel.B, $"Q{qNo} Option B", qNo == 1),
                    Choice.Create(ChoiceLabel.C, $"Q{qNo} Option C", qNo == 4),
                    Choice.Create(ChoiceLabel.D, $"Q{qNo} Option D", qNo is 2 or 5)
                ]);
            await questionRepo.AddQuestionWithChoicesAsync(teacher.UserId, question);
        }

        // Add an incomplete question to Draft quiz "Q"
        var draftQuestion = Question.Create(incompleteDraft.QuizId, 1, "Draft Only Question");
        draftQuestion.AddChoice(Choice.Create(ChoiceLabel.A, "Draft A", true));
        draftQuestion.AddChoice(Choice.Create(ChoiceLabel.B, "Draft B", false));
        draftQuestion.AddChoice(Choice.Create(ChoiceLabel.C, "Draft C", false));
        context.Questions.Add(draftQuestion);
        await context.SaveChangesAsync();

        var publishTime = new DateTime(2026, 12, 30, 15, 0, 0, DateTimeKind.Utc);
        var publisher = new EfQuizPublishPersistence(context);
        var publishResult = await publisher.PublishOwnedDraftAsync(teacher.UserId, publishedQuiz.QuizId, publishTime);
        Assert.True(publishResult.Succeeded);

        return (teacher, publishedQuiz, incompleteDraft, emptyDraft);
    }

    [Fact]
    public async Task Q17_ListPublishedQuizzesAsync_ReturnsOnlyPublishedQuizzesAndHidesAllDrafts()
    {
        using var database = new SqliteTestDatabase();
        var (_, publishedQuiz, _, _) = await SeedQuizzesAsync(database);

        var interceptor = new SqlCaptureInterceptor();
        var options = new DbContextOptionsBuilder<QuizDbContext>()
            .UseSqlite(database.ConnectionString)
            .AddInterceptors(interceptor)
            .Options;

        using var context = new QuizDbContext(options);
        var repo = new EfStudentQuizReadRepository(context);

        var catalog = await repo.ListPublishedQuizzesAsync();

        var single = Assert.Single(catalog);
        Assert.Equal(publishedQuiz.QuizId, single.QuizId);
        Assert.Equal("Week 1 Math Quiz", single.Title);
        Assert.Equal(5, single.QuestionCount);
        Assert.NotNull(single.PublishedAtUtc);
        Assert.DoesNotContain(catalog, q => q.Title == "Q" || q.Title == "Hidden Empty Draft");

        Assert.NotEmpty(interceptor.ExecutedCommands);
        Assert.All(interceptor.ExecutedCommands, sql =>
            Assert.DoesNotContain("is_correct", sql, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task ListPublishedQuizzesAsync_WhenOnlyDraftsExist_ReturnsEmptyList()
    {
        using var database = new SqliteTestDatabase();
        using (var setupContext = database.CreateContext())
        {
            await new DatabaseSeeder(setupContext, new IdentityPasswordHasher()).SeedUsersAsync("Demo@123");
            var teacher = await setupContext.Users.SingleAsync(u => u.Username == "teacher1");
            setupContext.Quizzes.Add(Quiz.CreateDraft(teacher.UserId, "Draft Only"));
            await setupContext.SaveChangesAsync();
        }

        using var context = database.CreateContext();
        var repo = new EfStudentQuizReadRepository(context);

        var catalog = await repo.ListPublishedQuizzesAsync();
        Assert.Empty(catalog);
    }

    [Fact]
    public async Task GetPublishedQuizDetailAsync_ReturnsOrderedQuestionsAndChoices_AndNeverQueriesIsCorrect()
    {
        using var database = new SqliteTestDatabase();
        var (_, publishedQuiz, _, _) = await SeedQuizzesAsync(database);

        var interceptor = new SqlCaptureInterceptor();
        var options = new DbContextOptionsBuilder<QuizDbContext>()
            .UseSqlite(database.ConnectionString)
            .AddInterceptors(interceptor)
            .Options;

        using var context = new QuizDbContext(options);
        var repo = new EfStudentQuizReadRepository(context);

        var detail = await repo.GetPublishedQuizDetailAsync(publishedQuiz.QuizId);

        Assert.NotNull(detail);
        Assert.Equal(publishedQuiz.QuizId, detail.QuizId);
        Assert.Equal("Week 1 Math Quiz", detail.Title);
        Assert.Equal(5, detail.Questions.Count);
        Assert.Equal(new[] { 1, 2, 3, 4, 5 }, detail.Questions.Select(q => q.QuestionNo));

        foreach (var question in detail.Questions)
        {
            Assert.Equal(4, question.Choices.Count);
            Assert.Equal(
                new[] { ChoiceLabel.A, ChoiceLabel.B, ChoiceLabel.C, ChoiceLabel.D },
                question.Choices.Select(c => c.Label));
            Assert.All(question.Choices, c => Assert.False(string.IsNullOrWhiteSpace(c.ChoiceText)));
        }

        Assert.NotEmpty(interceptor.ExecutedCommands);
        Assert.All(interceptor.ExecutedCommands, sql =>
            Assert.DoesNotContain("is_correct", sql, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task GetPublishedQuizDetailAsync_DeniesDraftMissingOrNonPositiveQuizIds()
    {
        using var database = new SqliteTestDatabase();
        var (_, _, incompleteDraft, emptyDraft) = await SeedQuizzesAsync(database);

        using var context = database.CreateContext();
        var repo = new EfStudentQuizReadRepository(context);

        Assert.Null(await repo.GetPublishedQuizDetailAsync(incompleteDraft.QuizId));
        Assert.Null(await repo.GetPublishedQuizDetailAsync(emptyDraft.QuizId));
        Assert.Null(await repo.GetPublishedQuizDetailAsync(99999));
        Assert.Null(await repo.GetPublishedQuizDetailAsync(0));
        Assert.Null(await repo.GetPublishedQuizDetailAsync(-1));
    }
}
