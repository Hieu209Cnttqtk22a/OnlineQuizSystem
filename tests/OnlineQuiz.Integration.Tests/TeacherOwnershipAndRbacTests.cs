using System.Net;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Application.Abstractions;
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

public sealed class TeacherOwnershipAndRbacTests
{
    private sealed record SeededUsers(int TeacherOneId, int StudentOneId, int TeacherTwoId);

    private static async Task<SeededUsers> SeedUsersAsync(SqliteTestDatabase database)
    {
        using var context = database.CreateContext();
        await new DatabaseSeeder(context, new IdentityPasswordHasher()).SeedUsersAsync("Demo@123");

        var teacherOne = await context.Users.SingleAsync(user => user.Username == "teacher1");
        var studentOne = await context.Users.SingleAsync(user => user.Username == "student1");
        var teacherTwo = new User(
            "teacher2",
            "Prof. Daniel Park",
            UserRole.Teacher,
            new IdentityPasswordHasher().HashPassword("teacher2", "Demo@123"));

        context.Users.Add(teacherTwo);
        await context.SaveChangesAsync();

        return new SeededUsers(teacherOne.UserId, studentOne.UserId, teacherTwo.UserId);
    }

    [Fact]
    public async Task StudentCannotCreateQuiz_DatabaseTriggerRejectsWithAuthzDenied()
    {
        using var database = new SqliteTestDatabase();
        var users = await SeedUsersAsync(database);

        using (var context = database.CreateContext())
        {
            var exception = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlRawAsync(
                    "INSERT INTO quizzes (teacher_id, title, created_at) VALUES ({0}, 'Student Quiz', '2026-01-01T00:00:00');",
                    users.StudentOneId));

            Assert.Contains("AUTHZ_DENIED", exception.Message, StringComparison.OrdinalIgnoreCase);
        }

        using (var context = database.CreateContext())
        {
            context.Quizzes.Add(Quiz.CreateDraft(users.StudentOneId, "Student Quiz"));
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            Assert.Contains(
                "AUTHZ_DENIED",
                exception.InnerException?.Message ?? exception.Message,
                StringComparison.OrdinalIgnoreCase);
        }

        using var verificationContext = database.CreateContext();
        Assert.Equal(0, await verificationContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task TeacherCanCreateQuiz_AfterTeacherRoleTriggerMigration()
    {
        using var database = new SqliteTestDatabase();
        var users = await SeedUsersAsync(database);

        using (var context = database.CreateContext())
        {
            context.Quizzes.Add(Quiz.CreateDraft(users.TeacherOneId, "Teacher One Quiz"));
            await context.SaveChangesAsync();
        }

        using var verificationContext = database.CreateContext();
        var stored = await verificationContext.Quizzes.SingleAsync();
        Assert.Equal(users.TeacherOneId, stored.TeacherId);
        Assert.Equal("Teacher One Quiz", stored.Title);
    }

    [Fact]
    public async Task OwnershipGuard_AllowsOnlyTheOwningTeacher()
    {
        using var database = new SqliteTestDatabase();
        var users = await SeedUsersAsync(database);

        int quizOneId;
        int quizTwoId;
        using (var context = database.CreateContext())
        {
            var quizOne = Quiz.CreateDraft(users.TeacherOneId, "Teacher One Quiz");
            var quizTwo = Quiz.CreateDraft(users.TeacherTwoId, "Teacher Two Quiz");
            context.Quizzes.AddRange(quizOne, quizTwo);
            await context.SaveChangesAsync();
            quizOneId = quizOne.QuizId;
            quizTwoId = quizTwo.QuizId;
        }

        using var guardContext = database.CreateContext();
        var guard = new EfQuizOwnershipGuard(guardContext);

        Assert.True(await guard.IsOwnedByTeacherAsync(quizOneId, users.TeacherOneId));
        Assert.False(await guard.IsOwnedByTeacherAsync(quizOneId, users.TeacherTwoId));
        Assert.False(await guard.IsOwnedByTeacherAsync(quizOneId, users.StudentOneId));
        Assert.True(await guard.IsOwnedByTeacherAsync(quizTwoId, users.TeacherTwoId));
        Assert.False(await guard.IsOwnedByTeacherAsync(quizTwoId, users.TeacherOneId));
        Assert.False(await guard.IsOwnedByTeacherAsync(0, users.TeacherOneId));
        Assert.False(await guard.IsOwnedByTeacherAsync(quizOneId, 0));
        Assert.False(await guard.IsOwnedByTeacherAsync(999999, users.TeacherOneId));
    }

    [Fact]
    public async Task AdminRole_IsRejectedByDatabaseCheckConstraint()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var exception = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlRawAsync(
                "INSERT INTO users (username, password_hash, role, full_name) VALUES ('admin1', 'hash', 'Admin', 'Admin User');"));

        Assert.Contains("CHECK constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task StudentDirectPostToTeacherRoute_ReturnsForbiddenAndWritesNoQuizRows()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateCookieClient();
        var signInResponse = await client.PostAsync(
            "/__test/signin",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["username"] = "student1",
                ["password"] = QuizWebApplicationFactory.DemoPassword
            }));
        Assert.Equal(HttpStatusCode.NoContent, signInResponse.StatusCode);

        var response = await client.PostAsync("/Teacher/Index", new StringContent(string.Empty));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        using var scope = factory.Services.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<QuizDbContext>();
        Assert.Equal(0, await dbContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task CurrentUser_ResolvesAuthenticatedCookieClaims()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateCookieClient();
        var signInResponse = await client.PostAsync(
            "/__test/signin",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["username"] = "student1",
                ["password"] = QuizWebApplicationFactory.DemoPassword
            }));
        Assert.Equal(HttpStatusCode.NoContent, signInResponse.StatusCode);

        var response = await client.GetAsync("/__test/current-user");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.StartsWith("True|", body);
        Assert.EndsWith("|student1|Student", body);
    }

    [Fact]
    public async Task CurrentUser_IsAnonymousWithoutCookie()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/__test/current-user");
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("False|||", body);
    }

    [Fact]
    public void OwnershipGuardAndCurrentUser_AreRegisteredInCompositionRoot()
    {
        using var factory = new QuizWebApplicationFactory();
        using var scope = factory.Services.CreateScope();

        Assert.NotNull(scope.ServiceProvider.GetRequiredService<IQuizOwnershipGuard>());
        Assert.NotNull(scope.ServiceProvider.GetRequiredService<ICurrentUser>());
    }
}
