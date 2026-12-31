using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Features.Quizzes.CreateDraft;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using OnlineQuiz.Integration.Tests.Web;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class CreateDraftQuizIntegrationTests
{
    private static async Task<(User Teacher, User Student)> SeedTeacherAndStudentAsync(SqliteTestDatabase database)
    {
        using var context = database.CreateContext();
        await new DatabaseSeeder(context, new IdentityPasswordHasher()).SeedUsersAsync("Demo@123");

        var teacher = await context.Users.SingleAsync(user => user.Username == "teacher1");
        var student = await context.Users.SingleAsync(user => user.Username == "student1");
        return (teacher, student);
    }

    [Fact]
    public async Task TC04_01_Q05_TeacherCreatesNormalDraftQuiz_PersistedInSqlite()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _) = await SeedTeacherAndStudentAsync(database);

        using var context = database.CreateContext();
        var useCase = new CreateDraftQuizUseCase(
            new EfUserRepository(context),
            new EfQuizRepository(context));

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(teacher.UserId, "  Week 1 Math Quiz  "));

        Assert.True(result.Succeeded);
        Assert.Equal(CreateDraftQuizFailureReason.None, result.FailureReason);
        Assert.True(result.QuizId > 0);
        Assert.Equal(teacher.UserId, result.TeacherId);
        Assert.Equal("Week 1 Math Quiz", result.Title);
        Assert.Equal(QuizStatus.Draft, result.Status);
        Assert.NotNull(result.CreatedAtUtc);
        Assert.Null(result.ErrorMessage);

        using var verifyContext = database.CreateContext();
        var persisted = await verifyContext.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == result.QuizId!.Value);
        Assert.Equal(teacher.UserId, persisted.TeacherId);
        Assert.Equal("Week 1 Math Quiz", persisted.Title);
        Assert.Equal(QuizStatus.Draft, persisted.Status);
        Assert.Null(persisted.PublishedAtUtc);
    }

    [Theory]
    [InlineData("Q")]
    [InlineData("  Q  ")]
    public async Task TC04_02_Q06_TeacherCreatesSingleCharTitleQ_AcceptedAndPersistedAsDraft(string title)
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _) = await SeedTeacherAndStudentAsync(database);

        using var context = database.CreateContext();
        var useCase = new CreateDraftQuizUseCase(
            new EfUserRepository(context),
            new EfQuizRepository(context));

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(teacher.UserId, title));

        Assert.True(result.Succeeded);
        Assert.True(result.QuizId > 0);
        Assert.Equal("Q", result.Title);
        Assert.Equal(QuizStatus.Draft, result.Status);

        using var verifyContext = database.CreateContext();
        var persisted = await verifyContext.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == result.QuizId!.Value);
        Assert.Equal("Q", persisted.Title);
        Assert.Equal(QuizStatus.Draft, persisted.Status);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("     ")]
    [InlineData("\t\r\n")]
    public async Task TC04_03_Q07_Q08_EmptyOrWhitespaceTitle_RejectedWithZeroDbWrites(string? invalidTitle)
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _) = await SeedTeacherAndStudentAsync(database);

        using (var context = database.CreateContext())
        {
            var useCase = new CreateDraftQuizUseCase(
                new EfUserRepository(context),
                new EfQuizRepository(context));

            var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(teacher.UserId, invalidTitle));

            Assert.False(result.Succeeded);
            Assert.Equal(CreateDraftQuizFailureReason.ValidationFailed, result.FailureReason);
            Assert.Equal(CreateDraftQuizResult.EmptyTitleMessage, result.ErrorMessage);
            Assert.Null(result.QuizId);
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(0, await verifyContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task TC04_04_Q09_CreatedDraft_PersistsAcrossFreshSqliteConnectionReload()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _) = await SeedTeacherAndStudentAsync(database);

        int quizId;
        using (var writeContext = database.CreateContext())
        {
            var useCase = new CreateDraftQuizUseCase(
                new EfUserRepository(writeContext),
                new EfQuizRepository(writeContext));

            var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(teacher.UserId, "Week 1 Math Quiz"));
            Assert.True(result.Succeeded);
            quizId = result.QuizId!.Value;
        }

        SqliteConnection.ClearAllPools();

        using var freshReadContext = database.CreateContext();
        var repository = new EfQuizRepository(freshReadContext);

        var reloadedById = await repository.GetByIdAsync(quizId);
        Assert.NotNull(reloadedById);
        Assert.Equal(quizId, reloadedById.QuizId);
        Assert.Equal(teacher.UserId, reloadedById.TeacherId);
        Assert.Equal("Week 1 Math Quiz", reloadedById.Title);
        Assert.Equal(QuizStatus.Draft, reloadedById.Status);
        Assert.Null(reloadedById.PublishedAtUtc);

        var teacherQuizzes = await repository.GetByTeacherIdAsync(teacher.UserId);
        var single = Assert.Single(teacherQuizzes);
        Assert.Equal(quizId, single.QuizId);
        Assert.Equal("Week 1 Math Quiz", single.Title);
    }

    [Fact]
    public async Task TC04_05_Q04_StudentCaller_RejectedWithForbiddenAndZeroDbWrites()
    {
        using var database = new SqliteTestDatabase();
        var (_, student) = await SeedTeacherAndStudentAsync(database);

        using (var context = database.CreateContext())
        {
            var useCase = new CreateDraftQuizUseCase(
                new EfUserRepository(context),
                new EfQuizRepository(context));

            var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(student.UserId, "Unauthorized Student Quiz"));

            Assert.False(result.Succeeded);
            Assert.Equal(CreateDraftQuizFailureReason.Forbidden, result.FailureReason);
            Assert.Equal(CreateDraftQuizResult.ForbiddenMessage, result.ErrorMessage);
            Assert.Null(result.QuizId);
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(0, await verifyContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task UnknownCallerId_RejectedWithForbiddenAndZeroDbWrites()
    {
        using var database = new SqliteTestDatabase();
        await SeedTeacherAndStudentAsync(database);

        using (var context = database.CreateContext())
        {
            var useCase = new CreateDraftQuizUseCase(
                new EfUserRepository(context),
                new EfQuizRepository(context));

            var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(99999, "Orphan Quiz"));

            Assert.False(result.Succeeded);
            Assert.Equal(CreateDraftQuizFailureReason.Forbidden, result.FailureReason);
            Assert.Null(result.QuizId);
        }

        using var verifyContext = database.CreateContext();
        Assert.Equal(0, await verifyContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task EfQuizRepository_GetByTeacherId_IsolatesQuizzesPerTeacher_AndHandlesInvalidIds()
    {
        using var database = new SqliteTestDatabase();
        var (teacher1, _) = await SeedTeacherAndStudentAsync(database);

        User teacher2;
        using (var setupContext = database.CreateContext())
        {
            var hasher = new IdentityPasswordHasher();
            teacher2 = new User("teacher2", "Prof. Jordan Lee", UserRole.Teacher, hasher.HashPassword("teacher2", "Demo@123"));
            setupContext.Users.Add(teacher2);
            await setupContext.SaveChangesAsync();

            var repo = new EfQuizRepository(setupContext);
            await repo.AddAsync(Quiz.CreateDraft(teacher1.UserId, "T1 Quiz 1", new DateTime(2026, 12, 30, 8, 0, 0, DateTimeKind.Utc)));
            await repo.AddAsync(Quiz.CreateDraft(teacher1.UserId, "T1 Quiz 2", new DateTime(2026, 12, 30, 9, 0, 0, DateTimeKind.Utc)));
            await repo.AddAsync(Quiz.CreateDraft(teacher2.UserId, "T2 Private Quiz", new DateTime(2026, 12, 30, 10, 0, 0, DateTimeKind.Utc)));
        }

        using var readContext = database.CreateContext();
        var readRepo = new EfQuizRepository(readContext);

        var t1Quizzes = await readRepo.GetByTeacherIdAsync(teacher1.UserId);
        Assert.Equal(2, t1Quizzes.Count);
        Assert.Equal("T1 Quiz 2", t1Quizzes[0].Title);
        Assert.Equal("T1 Quiz 1", t1Quizzes[1].Title);
        Assert.All(t1Quizzes, q => Assert.Equal(teacher1.UserId, q.TeacherId));

        var t2Quizzes = await readRepo.GetByTeacherIdAsync(teacher2.UserId);
        var onlyT2 = Assert.Single(t2Quizzes);
        Assert.Equal("T2 Private Quiz", onlyT2.Title);

        Assert.Null(await readRepo.GetByIdAsync(0));
        Assert.Null(await readRepo.GetByIdAsync(-5));
        Assert.Null(await readRepo.GetByIdAsync(99999));
        Assert.Empty(await readRepo.GetByTeacherIdAsync(0));
        Assert.Empty(await readRepo.GetByTeacherIdAsync(-1));
    }

    [Fact]
    public async Task WebCompositionRoot_ResolvesCreateDraftQuizUseCaseAndPersistsDraft()
    {
        using var factory = new QuizWebApplicationFactory();
        using var _ = factory.CreateNoCookieClient();

        using var scope = factory.Services.CreateScope();
        var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
        var quizRepository = scope.ServiceProvider.GetRequiredService<IQuizRepository>();
        var useCase = scope.ServiceProvider.GetRequiredService<ICreateDraftQuizUseCase>();

        var teacher = await userRepository.FindByUsernameAsync("teacher1");
        Assert.NotNull(teacher);

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(teacher.UserId, "Composition Root Draft"));
        Assert.True(result.Succeeded);
        Assert.True(result.QuizId > 0);

        var reloaded = await quizRepository.GetByIdAsync(result.QuizId!.Value);
        Assert.NotNull(reloaded);
        Assert.Equal("Composition Root Draft", reloaded.Title);
        Assert.Equal(QuizStatus.Draft, reloaded.Status);
    }
}
