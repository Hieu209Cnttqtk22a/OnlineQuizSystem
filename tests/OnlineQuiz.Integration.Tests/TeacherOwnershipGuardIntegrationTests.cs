using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class TeacherOwnershipGuardIntegrationTests
{
    private static async Task<(User TeacherA, User TeacherB, User Student)> SeedTwoTeachersAndStudentAsync(
        SqliteTestDatabase database)
    {
        using var context = database.CreateContext();
        var hasher = new IdentityPasswordHasher();
        await new DatabaseSeeder(context, hasher).SeedUsersAsync("Demo@123");

        var teacherB = new User("teacher2", "Prof. Owen Grant", UserRole.Teacher, hasher.HashPassword("teacher2", "Demo@123"));
        context.Users.Add(teacherB);
        await context.SaveChangesAsync();

        var teacherA = await context.Users.AsNoTracking().SingleAsync(user => user.Username == "teacher1");
        var student = await context.Users.AsNoTracking().SingleAsync(user => user.Username == "student1");
        return (teacherA, teacherB, student);
    }

    [Fact]
    public async Task Q03_InvalidAdminRole_IsRejectedByDatabaseCheckConstraint()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var exception = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlRawAsync(
                "INSERT INTO users (username, password_hash, role, full_name) VALUES ('admin_rbac', 'hash', 'Admin', 'Blocked Admin');"));

        Assert.Contains("CHECK constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, await context.Users.CountAsync());
    }

    [Fact]
    public async Task Q04_StudentRole_IsDeniedByOwnershipGuardAndDatabaseTrigger()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, student) = await SeedTwoTeachersAndStudentAsync(database);

        int teacherQuizId;
        using (var context = database.CreateContext())
        {
            var quiz = Quiz.CreateDraft(teacherA.UserId, "Teacher A Protected Quiz");
            context.Quizzes.Add(quiz);
            await context.SaveChangesAsync();
            teacherQuizId = quiz.QuizId;
        }

        using (var context = database.CreateContext())
        {
            var guard = new EfTeacherQuizOwnershipGuard(context);

            var accessResult = await guard.EnsureOwnsQuizAsync(student.UserId, teacherQuizId);
            var ownedQuiz = await guard.FindOwnedQuizAsync(student.UserId, teacherQuizId);

            Assert.Equal(OwnershipAccessStatus.Forbidden, accessResult.Status);
            Assert.False(accessResult.IsAllowed);
            Assert.Null(accessResult.QuizId);
            Assert.Null(ownedQuiz);

            context.Quizzes.Add(Quiz.CreateDraft(student.UserId, "Student Bypass Attempt"));
            var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
            Assert.Contains("AUTHZ_DENIED", exception.InnerException?.Message ?? exception.Message, StringComparison.Ordinal);
        }

        using var verificationContext = database.CreateContext();
        Assert.Equal(1, await verificationContext.Quizzes.CountAsync());
    }

    [Fact]
    public async Task CrossTeacherIsolation_AllowsOwnerAndForbidsOtherTeacherWithoutDataLeak()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, teacherB, _) = await SeedTwoTeachersAndStudentAsync(database);

        int quizAId;
        int quizBId;
        using (var context = database.CreateContext())
        {
            var quizA = Quiz.CreateDraft(teacherA.UserId, "Teacher A Private Draft");
            var quizB = Quiz.CreateDraft(teacherB.UserId, "Teacher B Private Draft");
            context.Quizzes.AddRange(quizA, quizB);
            await context.SaveChangesAsync();
            quizAId = quizA.QuizId;
            quizBId = quizB.QuizId;
        }

        using var readContext = database.CreateContext();
        var guard = new EfTeacherQuizOwnershipGuard(readContext);

        var teacherAOnOwn = await guard.EnsureOwnsQuizAsync(teacherA.UserId, quizAId);
        Assert.Equal(OwnershipAccessStatus.Allowed, teacherAOnOwn.Status);
        Assert.True(teacherAOnOwn.IsAllowed);
        Assert.Equal(quizAId, teacherAOnOwn.QuizId);

        var teacherAOnB = await guard.EnsureOwnsQuizAsync(teacherA.UserId, quizBId);
        Assert.Equal(OwnershipAccessStatus.Forbidden, teacherAOnB.Status);
        Assert.False(teacherAOnB.IsAllowed);
        Assert.Null(teacherAOnB.QuizId);

        var teacherBOnA = await guard.EnsureOwnsQuizAsync(teacherB.UserId, quizAId);
        Assert.Equal(OwnershipAccessStatus.Forbidden, teacherBOnA.Status);
        Assert.False(teacherBOnA.IsAllowed);
        Assert.Null(teacherBOnA.QuizId);

        var loadedOwn = await guard.FindOwnedQuizAsync(teacherA.UserId, quizAId);
        Assert.NotNull(loadedOwn);
        Assert.Equal("Teacher A Private Draft", loadedOwn.Title);
        Assert.Equal(teacherA.UserId, loadedOwn.TeacherId);

        var loadedCrossOwner = await guard.FindOwnedQuizAsync(teacherA.UserId, quizBId);
        Assert.Null(loadedCrossOwner);
    }

    [Fact]
    public async Task OwnershipGuard_ReturnsNotFoundForMissingQuizAndForbiddenForInvalidCaller()
    {
        using var database = new SqliteTestDatabase();
        var (teacherA, _, _) = await SeedTwoTeachersAndStudentAsync(database);

        using var context = database.CreateContext();
        var guard = new EfTeacherQuizOwnershipGuard(context);

        var missingQuiz = await guard.EnsureOwnsQuizAsync(teacherA.UserId, quizId: 9999);
        Assert.Equal(OwnershipAccessStatus.NotFound, missingQuiz.Status);
        Assert.Null(await guard.FindOwnedQuizAsync(teacherA.UserId, quizId: 9999));

        var nonPositiveQuiz = await guard.EnsureOwnsQuizAsync(teacherA.UserId, quizId: 0);
        Assert.Equal(OwnershipAccessStatus.NotFound, nonPositiveQuiz.Status);
        Assert.Null(await guard.FindOwnedQuizAsync(teacherA.UserId, quizId: 0));

        var unknownTeacher = await guard.EnsureOwnsQuizAsync(teacherId: 8888, quizId: 1);
        Assert.Equal(OwnershipAccessStatus.Forbidden, unknownTeacher.Status);
        Assert.Null(await guard.FindOwnedQuizAsync(teacherId: 8888, quizId: 1));

        var nonPositiveTeacher = await guard.EnsureOwnsQuizAsync(teacherId: 0, quizId: 1);
        Assert.Equal(OwnershipAccessStatus.Forbidden, nonPositiveTeacher.Status);
        Assert.Null(await guard.FindOwnedQuizAsync(teacherId: 0, quizId: 1));
    }
}
