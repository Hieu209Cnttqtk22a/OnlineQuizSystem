using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Features.Quizzes.CreateDraft;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using OnlineQuiz.Integration.Tests.Web;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class CreateDraftQuizUseCaseIntegrationTests
{
    private sealed record TestCurrentUser(
        bool IsAuthenticated,
        int? UserId,
        string? Username,
        string? Role) : ICurrentUser;

    private static async Task<(SqliteTestDatabase Database, int TeacherOneId, int StudentOneId)> SeedAsync()
    {
        var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        await new DatabaseSeeder(context, new IdentityPasswordHasher()).SeedUsersAsync("Demo@123");
        var teacherOne = await context.Users.SingleAsync(user => user.Username == "teacher1");
        var studentOne = await context.Users.SingleAsync(user => user.Username == "student1");
        return (database, teacherOne.UserId, studentOne.UserId);
    }

    private static TestCurrentUser Teacher(int userId) => new(true, userId, "teacher1", "Teacher");

    private static TestCurrentUser Student(int userId) => new(true, userId, "student1", "Student");

    [Fact]
    public async Task Teacher_CreatesDraftQuizWithNormalTitle_AndPersistsIt()
    {
        var (database, teacherOneId, _) = await SeedAsync();
        using var _database = database;

        int quizId;
        using (var context = database.CreateContext())
        {
            var useCase = new CreateDraftQuizUseCase(new EfQuizRepository(context), Teacher(teacherOneId));
            var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand("Week 1 Math Quiz"));
            Assert.True(result.Succeeded);
            Assert.NotNull(result.QuizId);
            quizId = result.QuizId!.Value;
        }

        using var verificationContext = database.CreateContext();
        var stored = await verificationContext.Quizzes.SingleAsync(quiz => quiz.QuizId == quizId);
        Assert.Equal("Week 1 Math Quiz", stored.Title);
        Assert.Equal(teacherOneId, stored.TeacherId);
        Assert.Equal(QuizStatus.Draft, stored.Status);
    }

    [Fact]
    public async Task Teacher_CreatesDraftQuizWithSingleCharacterTitle()
    {
        var (database, teacherOneId, _) = await SeedAsync();
        using var _database = database;

        using var context = database.CreateContext();
        var useCase = new CreateDraftQuizUseCase(new EfQuizRepository(context), Teacher(teacherOneId));

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand("Q"));

        Assert.True(result.Succeeded);
        var stored = await context.Quizzes.AsNoTracking().SingleAsync();
        Assert.Equal("Q", stored.Title);
        Assert.Equal(QuizStatus.Draft, stored.Status);
    }

    [Fact]
    public async Task Teacher_CreatesDraftQuizWithTrimmedTitle()
    {
        var (database, teacherOneId, _) = await SeedAsync();
        using var _database = database;

        using var context = database.CreateContext();
        var useCase = new CreateDraftQuizUseCase(new EfQuizRepository(context), Teacher(teacherOneId));

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand("  Week 1 Math Quiz  "));

        Assert.True(result.Succeeded);
        var stored = await context.Quizzes.AsNoTracking().SingleAsync();
        Assert.Equal("Week 1 Math Quiz", stored.Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task BlankOrWhitespaceTitle_IsRejected_AndWritesNoQuiz(string? title)
    {
        var (database, teacherOneId, _) = await SeedAsync();
        using var _database = database;

        using var context = database.CreateContext();
        var useCase = new CreateDraftQuizUseCase(new EfQuizRepository(context), Teacher(teacherOneId));

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(title));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizError.Validation, result.Error);
        Assert.Equal("Enter a quiz title.", result.ErrorMessage);
        Assert.Null(result.QuizId);
        Assert.Equal(0, await context.Quizzes.CountAsync());
    }

    [Fact]
    public async Task TitleLongerThanMaximum_IsRejected_AndWritesNoQuiz()
    {
        var (database, teacherOneId, _) = await SeedAsync();
        using var _database = database;

        using var context = database.CreateContext();
        var useCase = new CreateDraftQuizUseCase(new EfQuizRepository(context), Teacher(teacherOneId));

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(new string('a', 121)));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizError.Validation, result.Error);
        Assert.Equal(0, await context.Quizzes.CountAsync());
    }

    [Fact]
    public async Task Student_IsForbidden_AndWritesNoQuiz()
    {
        var (database, _, studentOneId) = await SeedAsync();
        using var _database = database;

        using var context = database.CreateContext();
        var useCase = new CreateDraftQuizUseCase(new EfQuizRepository(context), Student(studentOneId));

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand("Student Quiz"));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizError.Forbidden, result.Error);
        Assert.Null(result.QuizId);
        Assert.Equal(0, await context.Quizzes.CountAsync());
    }

    [Fact]
    public async Task AnonymousUser_IsForbidden_AndWritesNoQuiz()
    {
        var (database, _, _) = await SeedAsync();
        using var _database = database;

        using var context = database.CreateContext();
        var useCase = new CreateDraftQuizUseCase(
            new EfQuizRepository(context),
            new TestCurrentUser(false, null, null, null));

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand("Valid Title"));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizError.Forbidden, result.Error);
        Assert.Equal(0, await context.Quizzes.CountAsync());
    }

    [Fact]
    public void RequiredUseCasesAndRepositories_AreRegisteredInCompositionRoot()
    {
        using var factory = new QuizWebApplicationFactory();
        using var scope = factory.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ICreateDraftQuizUseCase>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IQuizRepository>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IQuizOwnershipGuard>());
    }
}
