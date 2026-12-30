using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class QuizPersistenceIntegrationTests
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
    public async Task Q04_StudentCannotCreateQuiz_BlockedByTeacherRoleTriggerWithZeroWrites()
    {
        using var database = new SqliteTestDatabase();
        var (_, student) = await SeedTeacherAndStudentAsync(database);

        using (var context = database.CreateContext())
        {
            context.Quizzes.Add(Quiz.CreateDraft(student.UserId, "Unauthorized Student Quiz"));

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            var innerMessage = exception.InnerException?.Message ?? exception.Message;
            Assert.Contains("AUTHZ_DENIED", innerMessage, StringComparison.Ordinal);
        }

        using var verificationContext = database.CreateContext();
        Assert.Equal(0, await verificationContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task Q04_ReassigningQuizOwnerToStudent_BlockedByTeacherRoleUpdateTrigger()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, student) = await SeedTeacherAndStudentAsync(database);

        int quizId;
        using (var context = database.CreateContext())
        {
            var quiz = Quiz.CreateDraft(teacher.UserId, "Teacher Owned Quiz");
            context.Quizzes.Add(quiz);
            await context.SaveChangesAsync();
            quizId = quiz.QuizId;
        }

        using (var context = database.CreateContext())
        {
            var exception = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"UPDATE quizzes SET teacher_id = {student.UserId} WHERE quiz_id = {quizId};"));

            Assert.Contains("AUTHZ_DENIED", exception.Message, StringComparison.Ordinal);
        }

        using var verificationContext = database.CreateContext();
        var persisted = await verificationContext.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == quizId);
        Assert.Equal(teacher.UserId, persisted.TeacherId);
    }

    [Fact]
    public async Task NonExistentTeacherId_RejectedByForeignKeyConstraint()
    {
        using var database = new SqliteTestDatabase();

        using (var context = database.CreateContext())
        {
            context.Quizzes.Add(Quiz.CreateDraft(teacherId: 99999, title: "Orphan Quiz"));

            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            var innerMessage = exception.InnerException?.Message ?? exception.Message;
            Assert.Contains("FOREIGN KEY constraint failed", innerMessage, StringComparison.OrdinalIgnoreCase);
        }

        using var verificationContext = database.CreateContext();
        Assert.Equal(0, await verificationContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task Q05_TeacherCreatesDraftQuiz_NormalTitlePersistedAsDraft()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _) = await SeedTeacherAndStudentAsync(database);

        using var context = database.CreateContext();
        var quiz = Quiz.CreateDraft(teacher.UserId, "Week 1 Math Quiz");
        context.Quizzes.Add(quiz);
        await context.SaveChangesAsync();

        var persisted = await context.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == quiz.QuizId);
        Assert.Equal(teacher.UserId, persisted.TeacherId);
        Assert.Equal("Week 1 Math Quiz", persisted.Title);
        Assert.Equal(QuizStatus.Draft, persisted.Status);
        Assert.Null(persisted.PublishedAtUtc);
    }

    [Fact]
    public async Task Q06_TeacherCreatesDraftQuiz_SingleCharacterTitleAccepted()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _) = await SeedTeacherAndStudentAsync(database);

        using var context = database.CreateContext();
        var quiz = Quiz.CreateDraft(teacher.UserId, "Q");
        context.Quizzes.Add(quiz);
        await context.SaveChangesAsync();

        var persisted = await context.Quizzes.AsNoTracking().SingleAsync(q => q.QuizId == quiz.QuizId);
        Assert.Equal("Q", persisted.Title);
        Assert.Equal(QuizStatus.Draft, persisted.Status);
    }

    [Fact]
    public async Task Q07_WhitespaceOnlyTitle_RejectedByTrimCheckConstraint()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _) = await SeedTeacherAndStudentAsync(database);

        using (var context = database.CreateContext())
        {
            var exception = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO quizzes (teacher_id, title, status) VALUES ({teacher.UserId}, {"   "}, {"Draft"});"));

            Assert.Contains("CHECK constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
        }

        using var verificationContext = database.CreateContext();
        Assert.Equal(0, await verificationContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task Q08_EmptyTitle_RejectedByTrimCheckConstraint()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _) = await SeedTeacherAndStudentAsync(database);

        using (var context = database.CreateContext())
        {
            var exception = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO quizzes (teacher_id, title, status) VALUES ({teacher.UserId}, {""}, {"Draft"});"));

            Assert.Contains("CHECK constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
        }

        using var verificationContext = database.CreateContext();
        Assert.Equal(0, await verificationContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task InvalidQuizStatus_RejectedByCheckConstraint()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _) = await SeedTeacherAndStudentAsync(database);

        using (var context = database.CreateContext())
        {
            var exception = await Assert.ThrowsAsync<SqliteException>(() =>
                context.Database.ExecuteSqlInterpolatedAsync(
                    $"INSERT INTO quizzes (teacher_id, title, status) VALUES ({teacher.UserId}, {"Valid Title"}, {"Archived"});"));

            Assert.Contains("CHECK constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
        }

        using var verificationContext = database.CreateContext();
        Assert.Equal(0, await verificationContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task RawSqlInsertOmittingStatus_DefaultsToDraft()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _) = await SeedTeacherAndStudentAsync(database);

        using (var context = database.CreateContext())
        {
            await context.Database.ExecuteSqlInterpolatedAsync(
                $"INSERT INTO quizzes (teacher_id, title) VALUES ({teacher.UserId}, {"Default Draft Quiz"});");
        }

        using var verificationContext = database.CreateContext();
        var persisted = await verificationContext.Quizzes.AsNoTracking().SingleAsync();
        Assert.Equal("Default Draft Quiz", persisted.Title);
        Assert.Equal(QuizStatus.Draft, persisted.Status);
        Assert.Null(persisted.PublishedAtUtc);
    }

    [Fact]
    public async Task Q09_DraftQuiz_PersistsAcrossFreshSqliteConnection()
    {
        using var database = new SqliteTestDatabase();
        var (teacher, _) = await SeedTeacherAndStudentAsync(database);
        var createdAt = new DateTime(2026, 12, 30, 9, 15, 0, DateTimeKind.Utc);

        int quizId;
        using (var writeContext = database.CreateContext())
        {
            var quiz = Quiz.CreateDraft(teacher.UserId, "Week 1 Math Quiz", createdAt);
            writeContext.Quizzes.Add(quiz);
            await writeContext.SaveChangesAsync();
            quizId = quiz.QuizId;
        }

        SqliteConnection.ClearAllPools();

        using var freshReadContext = database.CreateContext();
        var reloaded = await freshReadContext.Quizzes
            .AsNoTracking()
            .SingleAsync(q => q.QuizId == quizId);

        Assert.Equal(quizId, reloaded.QuizId);
        Assert.Equal(teacher.UserId, reloaded.TeacherId);
        Assert.Equal("Week 1 Math Quiz", reloaded.Title);
        Assert.Equal(QuizStatus.Draft, reloaded.Status);
        Assert.Equal(createdAt, reloaded.CreatedAtUtc);
        Assert.Null(reloaded.PublishedAtUtc);
    }

    [Fact]
    public async Task AddQuizzesMigration_DownAndUpRoundtrip_CleansAndRestoresTableAndTriggers()
    {
        using var database = new SqliteTestDatabase();

        using (var context = database.CreateContext())
        {
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync("20261230063009_AddUsers");
        }

        await using (var connection = new SqliteConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name IN ('quizzes', 'trg_quiz_teacher_role_only', 'trg_quiz_teacher_role_only_update');";
            Assert.Equal(0L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
        }

        using (var context = database.CreateContext())
        {
            var migrator = context.GetService<IMigrator>();
            await migrator.MigrateAsync();
        }

        await using (var connection = new SqliteConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            await using var cmd = connection.CreateCommand();
            cmd.CommandText = "SELECT COUNT(*) FROM sqlite_master WHERE name IN ('quizzes', 'trg_quiz_teacher_role_only', 'trg_quiz_teacher_role_only_update');";
            Assert.Equal(3L, Convert.ToInt64(await cmd.ExecuteScalarAsync()));
        }
    }
}
