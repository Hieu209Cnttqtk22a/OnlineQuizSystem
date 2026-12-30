using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class QuizPersistenceIntegrationTests
{
    private static async Task<int> SeedTeacherAsync(SqliteTestDatabase database, string username)
    {
        using var context = database.CreateContext();
        var hasher = new IdentityPasswordHasher();
        var user = new User(username, "Teacher " + username, UserRole.Teacher, hasher.HashPassword(username, "Demo@123"));
        context.Users.Add(user);
        await context.SaveChangesAsync();
        return user.UserId;
    }

    [Fact]
    public async Task Teacher_CanPersistDraftQuiz_WithNormalTitle()
    {
        using var database = new SqliteTestDatabase();
        var teacherId = await SeedTeacherAsync(database, "teacher1");

        using (var context = database.CreateContext())
        {
            var quiz = Quiz.CreateDraft(teacherId, "Week 1 Math Quiz");
            context.Quizzes.Add(quiz);
            await context.SaveChangesAsync();
            Assert.True(quiz.QuizId > 0);
        }

        using var verificationContext = database.CreateContext();
        var stored = await verificationContext.Quizzes.SingleAsync();

        Assert.Equal("Week 1 Math Quiz", stored.Title);
        Assert.Equal(teacherId, stored.TeacherId);
        Assert.Equal(QuizStatus.Draft, stored.Status);
        Assert.True(stored.CreatedAtUtc > DateTime.MinValue);
        Assert.Null(stored.PublishedAtUtc);
    }

    [Fact]
    public async Task Teacher_CanPersistSingleCharacterDraftTitle()
    {
        using var database = new SqliteTestDatabase();
        var teacherId = await SeedTeacherAsync(database, "teacher1");

        using (var context = database.CreateContext())
        {
            context.Quizzes.Add(Quiz.CreateDraft(teacherId, "Q"));
            await context.SaveChangesAsync();
        }

        using var verificationContext = database.CreateContext();
        var stored = await verificationContext.Quizzes.SingleAsync();
        Assert.Equal("Q", stored.Title);
        Assert.Equal(QuizStatus.Draft, stored.Status);
    }

    [Fact]
    public async Task DraftQuiz_PersistsAcrossFreshConnection()
    {
        using var database = new SqliteTestDatabase();
        var teacherId = await SeedTeacherAsync(database, "teacher1");

        using (var context = database.CreateContext())
        {
            context.Quizzes.Add(Quiz.CreateDraft(teacherId, "Week 1 Math Quiz"));
            await context.SaveChangesAsync();
        }

        using var reloadedContext = database.CreateContext();
        Assert.Equal(1, await reloadedContext.Quizzes.CountAsync());
        var stored = await reloadedContext.Quizzes.SingleAsync();
        Assert.Equal("Week 1 Math Quiz", stored.Title);
        Assert.Equal(QuizStatus.Draft, stored.Status);
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("")]
    public async Task WhitespaceOrEmptyTitle_IsRejectedByDatabaseCheckConstraint(string title)
    {
        using var database = new SqliteTestDatabase();
        var teacherId = await SeedTeacherAsync(database, "teacher1");
        using var context = database.CreateContext();

        var exception = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlRawAsync(
                "INSERT INTO quizzes (teacher_id, title, created_at) VALUES ({0}, {1}, '2026-01-01T00:00:00');",
                teacherId,
                title));

        Assert.Contains("CHECK constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, await context.Quizzes.CountAsync());
    }

    [Fact]
    public async Task Status_DefaultsToDraft_WhenOmittedFromInsert()
    {
        using var database = new SqliteTestDatabase();
        var teacherId = await SeedTeacherAsync(database, "teacher1");
        using var context = database.CreateContext();

        await context.Database.ExecuteSqlRawAsync(
            "INSERT INTO quizzes (teacher_id, title, created_at) VALUES ({0}, 'Defaulted Draft', '2026-01-01T00:00:00');",
            teacherId);

        var stored = await context.Quizzes.AsNoTracking().SingleAsync();
        Assert.Equal(QuizStatus.Draft, stored.Status);
    }

    [Fact]
    public async Task InvalidStatus_IsRejectedByDatabaseCheckConstraint()
    {
        using var database = new SqliteTestDatabase();
        var teacherId = await SeedTeacherAsync(database, "teacher1");
        using var context = database.CreateContext();

        var exception = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlRawAsync(
                "INSERT INTO quizzes (teacher_id, title, status, created_at) VALUES ({0}, 'Invalid Status', 'Archived', '2026-01-01T00:00:00');",
                teacherId));

        Assert.Contains("CHECK constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task QuizWithUnknownTeacher_IsRejectedByForeignKey()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var exception = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlRawAsync(
                "INSERT INTO quizzes (teacher_id, title, created_at) VALUES (9999, 'Orphan Quiz', '2026-01-01T00:00:00');"));

        Assert.Contains("FOREIGN KEY constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task SeededDefaultTeacher_CanOwnDraftQuiz()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        var hasher = new IdentityPasswordHasher();
        await new DatabaseSeeder(context, hasher).SeedUsersAsync("Demo@123");
        var teacher = await context.Users.SingleAsync(user => user.Username == "teacher1");

        context.Quizzes.Add(Quiz.CreateDraft(teacher.UserId, "Q"));
        await context.SaveChangesAsync();

        Assert.Equal(1, await context.Quizzes.CountAsync());
    }
}
