using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Features.Quizzes.AddQuestion;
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

public sealed class AddQuestionUseCaseIntegrationTests
{
    private static async Task<(User Teacher, User OtherTeacher, User Student, Quiz DraftQuiz)> SeedFixtureAsync(
        SqliteTestDatabase database)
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

        return (teacher, otherTeacher, student, quiz);
    }

    private static AddQuestionUseCase CreateUseCase(QuizDbContext context)
        => new(
            new EfUserRepository(context),
            new EfTeacherQuizOwnershipGuard(context),
            new EfQuestionChoiceRepository(context));

    [Fact]
    public async Task OwnerTeacher_AddsMcq_PersistsQuestionAndFourChoicesAtomically()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _, _, quiz) = await SeedFixtureAsync(database);

        int questionId;
        using (var context = database.CreateContext())
        {
            var result = await CreateUseCase(context).ExecuteAsync(new AddQuestionCommand(
                teacher.UserId,
                quiz.QuizId,
                "  Solve for x: 2x + 5 = 13.  ",
                " 3 ",
                " 4 ",
                " 6 ",
                " 9 ",
                ChoiceLabel.B));

            Assert.True(result.Succeeded);
            Assert.Equal(AddQuestionFailureReason.None, result.FailureReason);
            Assert.True(result.QuestionId > 0);
            Assert.Equal(quiz.QuizId, result.QuizId);
            Assert.Equal(1, result.QuestionNo);
            Assert.Equal("Solve for x: 2x + 5 = 13.", result.Stem);
            Assert.Null(result.ErrorMessage);
            questionId = result.QuestionId!.Value;
        }

        SqliteConnection.ClearAllPools();

        using var verifyContext = database.CreateContext();
        Assert.Equal(1, await verifyContext.Questions.CountAsync(q => q.QuizId == quiz.QuizId));
        Assert.Equal(4, await verifyContext.Choices.CountAsync(c => c.QuestionId == questionId));
        Assert.Equal(1, await verifyContext.Choices.CountAsync(c => c.QuestionId == questionId && c.IsCorrect));

        var repository = new EfQuestionChoiceRepository(verifyContext);
        var reloaded = Assert.Single(await repository.GetOwnedQuizQuestionsAsync(teacher.UserId, quiz.QuizId));
        Assert.Equal(questionId, reloaded.QuestionId);
        Assert.Equal(1, reloaded.QuestionNo);
        Assert.Equal("Solve for x: 2x + 5 = 13.", reloaded.Stem);
        Assert.Equal(
            new[] { ChoiceLabel.A, ChoiceLabel.B, ChoiceLabel.C, ChoiceLabel.D },
            reloaded.Choices.Select(choice => choice.Label));
        Assert.Equal(
            new[] { "3", "4", "6", "9" },
            reloaded.Choices.Select(choice => choice.ChoiceText));
        var correctChoice = Assert.Single(reloaded.Choices, choice => choice.IsCorrect);
        Assert.Equal(ChoiceLabel.B, correctChoice.Label);
    }

    [Fact]
    public async Task OwnerTeacher_MultipleQuestions_GetSequentialNumbersAndRemainOrdered()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _, _, quiz) = await SeedFixtureAsync(database);

        using (var context = database.CreateContext())
        {
            var useCase = CreateUseCase(context);

            var first = await useCase.ExecuteAsync(new AddQuestionCommand(
                teacher.UserId, quiz.QuizId, "First question", "A1", "B1", "C1", "D1", ChoiceLabel.A));
            var second = await useCase.ExecuteAsync(new AddQuestionCommand(
                teacher.UserId, quiz.QuizId, "Second question", "A2", "B2", "C2", "D2", ChoiceLabel.D));

            Assert.True(first.Succeeded);
            Assert.Equal(1, first.QuestionNo);
            Assert.True(second.Succeeded);
            Assert.Equal(2, second.QuestionNo);
            Assert.NotEqual(first.QuestionId, second.QuestionId);
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(2, await verifyContext.Questions.CountAsync(q => q.QuizId == quiz.QuizId));
        Assert.Equal(8, await verifyContext.Choices.CountAsync());
        Assert.Equal(2, await verifyContext.Choices.CountAsync(c => c.IsCorrect));

        var reloaded = await new EfQuestionChoiceRepository(verifyContext)
            .GetOwnedQuizQuestionsAsync(teacher.UserId, quiz.QuizId);
        Assert.Equal(new[] { 1, 2 }, reloaded.Select(question => question.QuestionNo));
        Assert.Equal(new[] { "First question", "Second question" }, reloaded.Select(question => question.Stem));
    }

    [Fact]
    public async Task NonOwnerTeacher_AndStudent_AreRejectedWithForbiddenAndZeroWrites()
    {
        using var database = new SqliteTestDatabase();
        var (_, otherTeacher, student, quiz) = await SeedFixtureAsync(database);

        using (var context = database.CreateContext())
        {
            var useCase = CreateUseCase(context);

            var otherTeacherResult = await useCase.ExecuteAsync(new AddQuestionCommand(
                otherTeacher.UserId, quiz.QuizId, "Cross-teacher inject", "A", "B", "C", "D", ChoiceLabel.A));
            Assert.False(otherTeacherResult.Succeeded);
            Assert.Equal(AddQuestionFailureReason.Forbidden, otherTeacherResult.FailureReason);
            Assert.Equal(AddQuestionResult.ForbiddenMessage, otherTeacherResult.ErrorMessage);

            var studentResult = await useCase.ExecuteAsync(new AddQuestionCommand(
                student.UserId, quiz.QuizId, "Student inject", "A", "B", "C", "D", ChoiceLabel.A));
            Assert.False(studentResult.Succeeded);
            Assert.Equal(AddQuestionFailureReason.Forbidden, studentResult.FailureReason);
            Assert.Equal(AddQuestionResult.ForbiddenMessage, studentResult.ErrorMessage);
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(0, await verifyContext.Questions.CountAsync());
        Assert.Equal(0, await verifyContext.Choices.CountAsync());
    }

    [Fact]
    public async Task PublishedQuiz_AddQuestion_RejectedWithQuizNotDraftAndZeroWrites()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _, _, quiz) = await SeedFixtureAsync(database);

        using (var setupContext = database.CreateContext())
        {
            var repository = new EfQuestionChoiceRepository(setupContext);
            await repository.AddQuestionWithChoicesAsync(
                teacher.UserId,
                Question.CreateWithFourChoices(
                    quiz.QuizId,
                    1,
                    "Publishable question",
                    [
                        Choice.Create(ChoiceLabel.A, "Alpha", true),
                        Choice.Create(ChoiceLabel.B, "Beta", false),
                        Choice.Create(ChoiceLabel.C, "Gamma", false),
                        Choice.Create(ChoiceLabel.D, "Delta", false)
                    ]));

            await setupContext.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE quizzes SET status = {"Published"}, published_at = CURRENT_TIMESTAMP WHERE quiz_id = {quiz.QuizId};");
        }

        using (var context = database.CreateContext())
        {
            var result = await CreateUseCase(context).ExecuteAsync(new AddQuestionCommand(
                teacher.UserId, quiz.QuizId, "After publish", "A", "B", "C", "D", ChoiceLabel.B));

            Assert.False(result.Succeeded);
            Assert.Equal(AddQuestionFailureReason.QuizNotDraft, result.FailureReason);
            Assert.Equal(AddQuestionResult.QuizNotDraftMessage, result.ErrorMessage);
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(1, await verifyContext.Questions.CountAsync());
        Assert.Equal(4, await verifyContext.Choices.CountAsync());
    }

    [Fact]
    public async Task InvalidMcqInput_RejectedWithValidationFailureAndZeroWrites()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _, _, quiz) = await SeedFixtureAsync(database);

        using (var context = database.CreateContext())
        {
            var useCase = CreateUseCase(context);

            var blankStem = await useCase.ExecuteAsync(new AddQuestionCommand(
                teacher.UserId, quiz.QuizId, "   ", "A", "B", "C", "D", ChoiceLabel.A));
            Assert.False(blankStem.Succeeded);
            Assert.Equal(AddQuestionFailureReason.ValidationFailed, blankStem.FailureReason);
            Assert.Equal(AddQuestionResult.EmptyStemMessage, blankStem.ErrorMessage);

            var blankChoice = await useCase.ExecuteAsync(new AddQuestionCommand(
                teacher.UserId, quiz.QuizId, "Valid stem", "A", "   ", "C", "D", ChoiceLabel.A));
            Assert.False(blankChoice.Succeeded);
            Assert.Equal(AddQuestionFailureReason.ValidationFailed, blankChoice.FailureReason);
            Assert.Equal(AddQuestionResult.ChoiceTextMessage(ChoiceLabel.B), blankChoice.ErrorMessage);

            var missingCorrectLabel = await useCase.ExecuteAsync(new AddQuestionCommand(
                teacher.UserId, quiz.QuizId, "Valid stem", "A", "B", "C", "D", null));
            Assert.False(missingCorrectLabel.Succeeded);
            Assert.Equal(AddQuestionFailureReason.ValidationFailed, missingCorrectLabel.FailureReason);
            Assert.Equal(AddQuestionResult.CorrectLabelMessage, missingCorrectLabel.ErrorMessage);
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(0, await verifyContext.Questions.CountAsync());
        Assert.Equal(0, await verifyContext.Choices.CountAsync());
    }

    [Fact]
    public async Task UnknownQuiz_ReturnsQuizNotFoundWithZeroWrites()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _, _, _) = await SeedFixtureAsync(database);

        using (var context = database.CreateContext())
        {
            var result = await CreateUseCase(context).ExecuteAsync(new AddQuestionCommand(
                teacher.UserId, 99999, "Orphan question", "A", "B", "C", "D", ChoiceLabel.A));

            Assert.False(result.Succeeded);
            Assert.Equal(AddQuestionFailureReason.QuizNotFound, result.FailureReason);
            Assert.Equal(AddQuestionResult.QuizNotFoundMessage, result.ErrorMessage);
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(0, await verifyContext.Questions.CountAsync());
        Assert.Equal(0, await verifyContext.Choices.CountAsync());
    }

    [Fact]
    public async Task MidWriteFailure_RollsBackQuestionAndChoicesAtomically()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _, _, quiz) = await SeedFixtureAsync(database);

        using (var setupContext = database.CreateContext())
        {
            await setupContext.Database.ExecuteSqlRawAsync(
                """
                CREATE TRIGGER trg_test_fail_on_choice_c
                BEFORE INSERT ON choices
                FOR EACH ROW
                WHEN NEW.label = 'C'
                BEGIN
                    SELECT RAISE(ABORT, 'SIMULATED_MID_WRITE_FAILURE');
                END;
                """);
        }

        using (var context = database.CreateContext())
        {
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() =>
                CreateUseCase(context).ExecuteAsync(new AddQuestionCommand(
                    teacher.UserId,
                    quiz.QuizId,
                    "Must roll back atomically",
                    "A text",
                    "B text",
                    "C text",
                    "D text",
                    ChoiceLabel.A)));

            Assert.Contains(
                "SIMULATED_MID_WRITE_FAILURE",
                exception.InnerException?.Message ?? exception.Message,
                StringComparison.Ordinal);
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(0, await verifyContext.Questions.CountAsync());
        Assert.Equal(0, await verifyContext.Choices.CountAsync());
    }

    [Fact]
    public async Task WebCompositionRoot_ResolvesAddQuestionUseCaseAndPersistsQuestion()
    {
        using var factory = new QuizWebApplicationFactory();
        using var _ = factory.CreateNoCookieClient();

        using var scope = factory.Services.CreateScope();
        var useCase = scope.ServiceProvider.GetRequiredService<IAddQuestionUseCase>();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var quizRepository = scope.ServiceProvider.GetRequiredService<IQuizRepository>();
        var questionRepository = scope.ServiceProvider.GetRequiredService<IQuestionChoiceRepository>();

        var teacher = await userRepository.FindByUsernameAsync("teacher1");
        Assert.NotNull(teacher);

        var draft = await quizRepository.AddAsync(Quiz.CreateDraft(teacher.UserId, "Composition Root Draft"));

        var result = await useCase.ExecuteAsync(new AddQuestionCommand(
            teacher.UserId,
            draft.QuizId,
            "What is 2 + 2?",
            "3",
            "4",
            "5",
            "6",
            ChoiceLabel.B));

        Assert.True(result.Succeeded);
        Assert.True(result.QuestionId > 0);

        var reloaded = await questionRepository.GetOwnedQuizQuestionsAsync(teacher.UserId, draft.QuizId);
        var question = Assert.Single(reloaded);
        Assert.Equal("What is 2 + 2?", question.Stem);
        Assert.Equal(4, question.Choices.Count);
        Assert.Equal(ChoiceLabel.B, Assert.Single(question.Choices, choice => choice.IsCorrect).Label);
    }
}
