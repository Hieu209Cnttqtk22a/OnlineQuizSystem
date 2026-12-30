using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Features.Authentication.SignIn;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;
using OnlineQuiz.Integration.Tests.Infrastructure;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class SignInIntegrationTests
{
    private static async Task<(SqliteTestDatabase Database, SignInUseCase UseCase)> CreateSeededSutAsync()
    {
        var database = new SqliteTestDatabase();
        var context = database.CreateContext();
        var hasher = new IdentityPasswordHasher();
        await new DatabaseSeeder(context, hasher).SeedUsersAsync("Demo@123");
        var useCase = new SignInUseCase(new EfUserRepository(context), hasher);
        return (database, useCase);
    }

    [Fact]
    public async Task SeededTeacher_WithCorrectPassword_SignsInAsTeacher()
    {
        var (database, useCase) = await CreateSeededSutAsync();
        using var _ = database;

        var result = await useCase.ExecuteAsync(new SignInCommand("teacher1", "Demo@123"));

        Assert.True(result.Succeeded);
        Assert.Equal("teacher1", result.Username);
        Assert.Equal("Dr. Maya Chen", result.FullName);
        Assert.Equal("Teacher", result.Role);
        Assert.True(result.UserId > 0);
    }

    [Fact]
    public async Task SeededStudent_WithCorrectPassword_SignsInAsStudent()
    {
        var (database, useCase) = await CreateSeededSutAsync();
        using var _ = database;

        var result = await useCase.ExecuteAsync(new SignInCommand("student1", "Demo@123"));

        Assert.True(result.Succeeded);
        Assert.Equal("student1", result.Username);
        Assert.Equal("Alex Rivera", result.FullName);
        Assert.Equal("Student", result.Role);
    }

    [Fact]
    public async Task UsernameWithSurroundingWhitespace_StillSignsIn()
    {
        var (database, useCase) = await CreateSeededSutAsync();
        using var _ = database;

        var result = await useCase.ExecuteAsync(new SignInCommand("  teacher1  ", "Demo@123"));

        Assert.True(result.Succeeded);
        Assert.Equal("teacher1", result.Username);
    }

    [Fact]
    public async Task WrongPassword_AndUnknownUser_ReturnIdenticalGenericFailure()
    {
        var (database, useCase) = await CreateSeededSutAsync();
        using var _ = database;

        var wrongPassword = await useCase.ExecuteAsync(new SignInCommand("teacher1", "Wrong@123"));
        var unknownUser = await useCase.ExecuteAsync(new SignInCommand("does-not-exist", "Demo@123"));

        Assert.False(wrongPassword.Succeeded);
        Assert.False(unknownUser.Succeeded);
        Assert.Equal(SignInResult.InvalidCredentialsMessage, wrongPassword.ErrorMessage);
        Assert.Equal(wrongPassword.ErrorMessage, unknownUser.ErrorMessage);
        Assert.Equal(0, wrongPassword.UserId);
        Assert.Equal(0, unknownUser.UserId);
    }

    [Fact]
    public async Task BlankCredentials_FailWithoutSigningIn()
    {
        var (database, useCase) = await CreateSeededSutAsync();
        using var _ = database;

        var emptyUsername = await useCase.ExecuteAsync(new SignInCommand(string.Empty, "Demo@123"));
        var emptyPassword = await useCase.ExecuteAsync(new SignInCommand("teacher1", string.Empty));

        Assert.False(emptyUsername.Succeeded);
        Assert.False(emptyPassword.Succeeded);
    }
}
