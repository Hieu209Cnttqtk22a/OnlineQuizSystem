using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Features.Quizzes.Publish;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using OnlineQuiz.Integration.Tests.Web;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class PublishQuizUseCaseIntegrationTests
{
    private static async Task<(User Teacher, User OtherTeacher, User Student, Quiz DraftQuiz)> SeedFixtureAsync(
        SqliteTestDatabase database,
        bool addCompleteQuestion = true)
    {
        using var context = database.CreateContext();
        var hasher = new IdentityPasswordHasher();
        await new DatabaseSeeder(context, hasher).SeedUsersAsync("Demo@123");

        var otherTeacher = new User("teacher2", "Prof. Owen Grant", UserRole.Teacher, hasher.HashPassword("teacher2", "Demo@123"));
        context.Users.Add(otherTeacher);
        await context.SaveChangesAsync();

        var teacher = await context.Users.SingleAsync(user => user.Username == "teacher1");
        var student = await context.Users.SingleAsync(user => user.Username == "student1");

        var quiz = Quiz.CreateDraft(teacher.UserId, "Week 1 Math Quiz");
        context.Quizzes.Add(quiz);
        await context.SaveChangesAsync();

        if (addCompleteQuestion)
        {
            var repository = new EfQuestionChoiceRepository(context);
            await repository.AddQuestionWithChoicesAsync(
                teacher.UserId,
                Question.CreateWithFourChoices(
                    quiz.QuizId,
                    1,
                    "Solve for x: 2x + 5 = 13.",
                    [
                        Choice.Create(ChoiceLabel.A, "3", false),
                        Choice.Create(ChoiceLabel.B, "4", true),
                        Choice.Create(ChoiceLabel.C, "6", false),
                        Choice.Create(ChoiceLabel.D, "9", false)
                    ]));
        }

        return (teacher, otherTeacher, student, quiz);
    }

    private static PublishQuizUseCase CreateUseCase(QuizDbContext context)
        => new(new EfUserRepository(context), new EfQuizPublishRepository(context));

    private static Question CompleteQuestion(int quizId, int questionNo, ChoiceLabel correctLabel = ChoiceLabel.A)
        => Question.CreateWithFourChoices(
            quizId,
            questionNo,
            $"Question {questionNo}",
            [
                Choice.Create(ChoiceLabel.A, "Alpha", correctLabel == ChoiceLabel.A),
                Choice.Create(ChoiceLabel.B, "Beta", correctLabel == ChoiceLabel.B),
                Choice.Create(ChoiceLabel.C, "Gamma", correctLabel == ChoiceLabel.C),
                Choice.Create(ChoiceLabel.D, "Delta", correctLabel == ChoiceLabel.D)
            ]);

    [Fact]
    public async Task OwnerTeacher_ValidDraftQuiz_PublishesAndPersistsStateAcrossFreshConnection()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _, _, quiz) = await SeedFixtureAsync(database);

        PublishQuizResult result;
        using (var context = database.CreateContext())
        {
            result = await CreateUseCase(context).ExecuteAsync(new PublishQuizCommand(teacher.UserId, quiz.QuizId));
        }

        Assert.True(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.None, result.FailureReason);
        Assert.Equal(quiz.QuizId, result.QuizId);
        Assert.Equal(QuizStatus.Published, result.Status);
        Assert.NotNull(result.PublishedAtUtc);
        Assert.Equal(DateTimeKind.Utc, result.PublishedAtUtc!.Value.Kind);
        Assert.Null(result.ErrorMessage);

        SqliteConnection.ClearAllPools();

        using var verifyContext = database.CreateContext();
        var persisted = await verifyContext.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == quiz.QuizId);
        Assert.Equal(QuizStatus.Published, persisted.Status);
        Assert.NotNull(persisted.PublishedAtUtc);
        Assert.True(Math.Abs((persisted.PublishedAtUtc.Value - result.PublishedAtUtc!.Value).TotalSeconds) < 1);

        var reloaded = await new EfQuizRepository(verifyContext).GetByIdAsync(quiz.QuizId);
        Assert.NotNull(reloaded);
        Assert.Equal(QuizStatus.Published, reloaded.Status);
    }

    [Fact]
    public async Task OwnerTeacher_ZeroQuestionQuiz_RejectedWithInvalidQuizAndStaysDraft()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _, _, quiz) = await SeedFixtureAsync(database, addCompleteQuestion: false);

        using (var context = database.CreateContext())
        {
            var result = await CreateUseCase(context).ExecuteAsync(new PublishQuizCommand(teacher.UserId, quiz.QuizId));

            Assert.False(result.Succeeded);
            Assert.Equal(PublishQuizFailureReason.InvalidQuiz, result.FailureReason);
            Assert.Contains("at least 1 complete question", result.ErrorMessage);
            Assert.Null(result.QuizId);
            Assert.Null(result.Status);
            Assert.Null(result.PublishedAtUtc);
        }

        using var verifyContext = database.CreateContext();
        var persisted = await verifyContext.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == quiz.QuizId);
        Assert.Equal(QuizStatus.Draft, persisted.Status);
        Assert.Null(persisted.PublishedAtUtc);
    }

    [Fact]
    public async Task OwnerTeacher_IncompleteQuestion_RejectedWithInvalidQuizAndStaysDraft()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _, _, quiz) = await SeedFixtureAsync(database, addCompleteQuestion: false);

        using (var setupContext = database.CreateContext())
        {
            var incomplete = Question.Create(quiz.QuizId, 1, "Incomplete question");
            incomplete.AddChoice(Choice.Create(ChoiceLabel.A, "Alpha", true));
            incomplete.AddChoice(Choice.Create(ChoiceLabel.B, "Beta", false));
            incomplete.AddChoice(Choice.Create(ChoiceLabel.C, "Gamma", false));
            setupContext.Questions.Add(incomplete);
            await setupContext.SaveChangesAsync();
        }

        using (var context = database.CreateContext())
        {
            var result = await CreateUseCase(context).ExecuteAsync(new PublishQuizCommand(teacher.UserId, quiz.QuizId));

            Assert.False(result.Succeeded);
            Assert.Equal(PublishQuizFailureReason.InvalidQuiz, result.FailureReason);
            Assert.Contains("Question 1 must have exactly 4 choices (A-D)", result.ErrorMessage);
        }

        using var verifyContext = database.CreateContext();
        var persisted = await verifyContext.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == quiz.QuizId);
        Assert.Equal(QuizStatus.Draft, persisted.Status);
        Assert.Null(persisted.PublishedAtUtc);
    }

    [Fact]
    public async Task OwnerTeacher_QuestionWithoutCorrectChoice_RejectedWithInvalidQuizAndStaysDraft()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _, _, quiz) = await SeedFixtureAsync(database, addCompleteQuestion: false);

        using (var setupContext = database.CreateContext())
        {
            var noKey = Question.Create(quiz.QuizId, 1, "No correct key question");
            noKey.AddChoice(Choice.Create(ChoiceLabel.A, "Alpha", false));
            noKey.AddChoice(Choice.Create(ChoiceLabel.B, "Beta", false));
            noKey.AddChoice(Choice.Create(ChoiceLabel.C, "Gamma", false));
            noKey.AddChoice(Choice.Create(ChoiceLabel.D, "Delta", false));
            setupContext.Questions.Add(noKey);
            await setupContext.SaveChangesAsync();
        }

        using (var context = database.CreateContext())
        {
            var result = await CreateUseCase(context).ExecuteAsync(new PublishQuizCommand(teacher.UserId, quiz.QuizId));

            Assert.False(result.Succeeded);
            Assert.Equal(PublishQuizFailureReason.InvalidQuiz, result.FailureReason);
            Assert.Contains("Question 1 must have exactly 1 correct choice", result.ErrorMessage);
        }

        using var verifyContext = database.CreateContext();
        var persisted = await verifyContext.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == quiz.QuizId);
        Assert.Equal(QuizStatus.Draft, persisted.Status);
        Assert.Null(persisted.PublishedAtUtc);
    }

    [Fact]
    public async Task NonOwnerTeacher_AndStudent_AreForbiddenAndQuizStaysDraft()
    {
        using var database = new SqliteTestDatabase();
        var (_, otherTeacher, student, quiz) = await SeedFixtureAsync(database);

        using (var context = database.CreateContext())
        {
            var useCase = CreateUseCase(context);

            var otherTeacherResult = await useCase.ExecuteAsync(new PublishQuizCommand(otherTeacher.UserId, quiz.QuizId));
            Assert.False(otherTeacherResult.Succeeded);
            Assert.Equal(PublishQuizFailureReason.Forbidden, otherTeacherResult.FailureReason);
            Assert.Equal(PublishQuizResult.ForbiddenMessage, otherTeacherResult.ErrorMessage);

            var studentResult = await useCase.ExecuteAsync(new PublishQuizCommand(student.UserId, quiz.QuizId));
            Assert.False(studentResult.Succeeded);
            Assert.Equal(PublishQuizFailureReason.Forbidden, studentResult.FailureReason);
            Assert.Equal(PublishQuizResult.ForbiddenMessage, studentResult.ErrorMessage);
        }

        using var verifyContext = database.CreateContext();
        var persisted = await verifyContext.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == quiz.QuizId);
        Assert.Equal(QuizStatus.Draft, persisted.Status);
        Assert.Null(persisted.PublishedAtUtc);
    }

    [Fact]
    public async Task AlreadyPublishedQuiz_ReturnsAlreadyPublishedAndPreservesOriginalTimestamp()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _, _, quiz) = await SeedFixtureAsync(database);

        DateTime firstPublishedAt;
        using (var context = database.CreateContext())
        {
            var first = await CreateUseCase(context).ExecuteAsync(new PublishQuizCommand(teacher.UserId, quiz.QuizId));
            Assert.True(first.Succeeded);
            firstPublishedAt = first.PublishedAtUtc!.Value;
        }

        using (var context = database.CreateContext())
        {
            var second = await CreateUseCase(context).ExecuteAsync(new PublishQuizCommand(teacher.UserId, quiz.QuizId));

            Assert.False(second.Succeeded);
            Assert.Equal(PublishQuizFailureReason.AlreadyPublished, second.FailureReason);
            Assert.Equal(PublishQuizResult.AlreadyPublishedMessage, second.ErrorMessage);
        }

        using var verifyContext = database.CreateContext();
        var persisted = await verifyContext.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == quiz.QuizId);
        Assert.Equal(QuizStatus.Published, persisted.Status);
        Assert.NotNull(persisted.PublishedAtUtc);
        Assert.True(Math.Abs((persisted.PublishedAtUtc.Value - firstPublishedAt).TotalSeconds) < 1);
    }

    [Fact]
    public async Task UnknownQuiz_ReturnsQuizNotFoundWithZeroWrites()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _, _, quiz) = await SeedFixtureAsync(database);

        using (var context = database.CreateContext())
        {
            var result = await CreateUseCase(context).ExecuteAsync(new PublishQuizCommand(teacher.UserId, 99999));

            Assert.False(result.Succeeded);
            Assert.Equal(PublishQuizFailureReason.QuizNotFound, result.FailureReason);
            Assert.Equal(PublishQuizResult.QuizNotFoundMessage, result.ErrorMessage);
        }

        using var verifyContext = database.CreateContext();
        var persisted = await verifyContext.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == quiz.QuizId);
        Assert.Equal(QuizStatus.Draft, persisted.Status);
    }

    [Fact]
    public async Task WebCompositionRoot_ResolvesPublishQuizUseCaseAndPublishesQuiz()
    {
        using var factory = new QuizWebApplicationFactory();
        using var _ = factory.CreateNoCookieClient();

        using var scope = factory.Services.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<IPublishQuizUseCase>();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var quizRepository = scope.ServiceProvider.GetRequiredService<IQuizRepository>();
        var questionRepository = scope.ServiceProvider.GetRequiredService<IQuestionChoiceRepository>();

        var teacher = await userRepository.FindByUsernameAsync("teacher1");
        Assert.NotNull(teacher);

        var draft = await quizRepository.AddAsync(Quiz.CreateDraft(teacher.UserId, "Composition Root Publish"));
        await questionRepository.AddQuestionWithChoicesAsync(
            teacher.UserId,
            CompleteQuestion(draft.QuizId, 1, ChoiceLabel.D));

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(teacher.UserId, draft.QuizId));

        Assert.True(result.Succeeded);
        Assert.Equal(QuizStatus.Published, result.Status);

        var reloaded = await quizRepository.GetByIdAsync(draft.QuizId);
        Assert.NotNull(reloaded);
        Assert.Equal(QuizStatus.Published, reloaded.Status);
        Assert.NotNull(reloaded.PublishedAtUtc);
    }
}
