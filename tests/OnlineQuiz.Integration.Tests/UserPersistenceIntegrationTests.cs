using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class UserPersistenceIntegrationTests
{
    [Fact]
    public async Task Seed_CreatesThreeDefaultAccountsWithHashedPasswords()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        var hasher = new IdentityPasswordHasher();
        var seeder = new DatabaseSeeder(context, hasher);

        var created = await seeder.SeedUsersAsync("Demo@123");

        Assert.Equal(3, created);

        var users = await context.Users.AsNoTracking().OrderBy(user => user.UserId).ToListAsync();
        Assert.Equal(3, users.Count);
        Assert.Equal(new[] { "teacher1", "student1", "student2" }, users.Select(user => user.Username));
        Assert.Equal(UserRole.Teacher, users[0].Role);
        Assert.Equal(UserRole.Student, users[1].Role);
        Assert.Equal(UserRole.Student, users[2].Role);

        foreach (var user in users)
        {
            Assert.NotEqual("Demo@123", user.PasswordHash);
            Assert.True(hasher.VerifyPassword(user.Username, user.PasswordHash, "Demo@123"));
            Assert.False(hasher.VerifyPassword(user.Username, user.PasswordHash, "Wrong@123"));
        }
    }

    [Fact]
    public async Task Seed_IsIdempotent()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        var seeder = new DatabaseSeeder(context, new IdentityPasswordHasher());

        await seeder.SeedUsersAsync("Demo@123");
        var secondRunCreated = await seeder.SeedUsersAsync("Demo@123");

        Assert.Equal(0, secondRunCreated);
        Assert.Equal(3, await context.Users.CountAsync());
    }

    [Fact]
    public async Task DuplicateUsername_IsRejectedByUniqueIndex()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();
        await new DatabaseSeeder(context, new IdentityPasswordHasher()).SeedUsersAsync("Demo@123");

        context.Users.Add(new User("teacher1", "Duplicate Teacher", UserRole.Teacher, "some-hash"));

        var exception = await Assert.ThrowsAsync<DbUpdateException>(() => context.SaveChangesAsync());
        Assert.Contains("UNIQUE", exception.InnerException?.Message ?? exception.Message, StringComparison.OrdinalIgnoreCase);

        using var verificationContext = database.CreateContext();
        Assert.Equal(3, await verificationContext.Users.CountAsync());
        Assert.Equal(1, await verificationContext.Users.CountAsync(user => user.Username == "teacher1"));
    }

    [Fact]
    public async Task AdminRole_IsRejectedByCheckConstraint()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var exception = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlRawAsync(
                "INSERT INTO users (username, password_hash, role, full_name) VALUES ('admin1', 'hash', 'Admin', 'Admin User');"));

        Assert.Contains("CHECK constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(0, await context.Users.CountAsync());
    }

    [Fact]
    public async Task ShortUsername_IsRejectedByCheckConstraint()
    {
        using var database = new SqliteTestDatabase();
        using var context = database.CreateContext();

        var exception = await Assert.ThrowsAsync<SqliteException>(() =>
            context.Database.ExecuteSqlRawAsync(
                "INSERT INTO users (username, password_hash, role, full_name) VALUES ('ab', 'hash', 'Student', 'Short User');"));

        Assert.Contains("CHECK constraint failed", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ForeignKeys_AreEnabledOnEachConnection()
    {
        using var database = new SqliteTestDatabase();
        await using var connection = new SqliteConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "PRAGMA foreign_keys;";

        var result = await command.ExecuteScalarAsync();

        Assert.Equal(1L, Convert.ToInt64(result));
    }

    [Fact]
    public void PasswordHasher_ProducesSaltedHashesAndVerifiesPasswords()
    {
        var hasher = new IdentityPasswordHasher();

        var firstHash = hasher.HashPassword("student1", "Demo@123");
        var secondHash = hasher.HashPassword("student1", "Demo@123");

        Assert.NotEqual(firstHash, secondHash);
        Assert.True(hasher.VerifyPassword("student1", firstHash, "Demo@123"));
        Assert.True(hasher.VerifyPassword("student1", secondHash, "Demo@123"));
        Assert.False(hasher.VerifyPassword("student1", firstHash, "Wrong@123"));
        Assert.False(hasher.VerifyPassword("student1", string.Empty, "Demo@123"));
    }

    [Fact]
    public async Task User_PersistsAcrossFreshContext()
    {
        using var database = new SqliteTestDatabase();

        int userId;
        using (var context = database.CreateContext())
        {
            var user = new User("student1", "Alex Rivera", UserRole.Student, "hash-value");
            context.Users.Add(user);
            await context.SaveChangesAsync();
            userId = user.UserId;
        }

        using var reloadedContext = database.CreateContext();
        var reloaded = await reloadedContext.Users.SingleAsync(user => user.UserId == userId);

        Assert.Equal("student1", reloaded.Username);
        Assert.Equal("Alex Rivera", reloaded.FullName);
        Assert.Equal(UserRole.Student, reloaded.Role);
        Assert.Equal("hash-value", reloaded.PasswordHash);
    }
}
