using OnlineQuiz.Application.Features.Authentication.SignIn;
using OnlineQuiz.Application.Tests.Fakes;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using Xunit;

namespace OnlineQuiz.Application.Tests;

public sealed class SignInUseCaseTests
{
    private static (SignInUseCase UseCase, FakeUserRepository Repository, FakePasswordVerifier Verifier) CreateSut()
    {
        var repository = new FakeUserRepository();
        var verifier = new FakePasswordVerifier();
        return (new SignInUseCase(repository, verifier), repository, verifier);
    }

    [Fact]
    public async Task Teacher_CorrectCredentials_ReturnsTeacherAccountWithoutError()
    {
        var (useCase, repository, verifier) = CreateSut();
        repository.UsersByUsername["teacher1"] = new User("teacher1", "Dr. Maya Chen", UserRole.Teacher, "stored-hash");
        verifier.Handler = (_, hash, password) => hash == "stored-hash" && password == "Demo@123";

        var result = await useCase.ExecuteAsync(new SignInCommand("teacher1", "Demo@123"));

        Assert.True(result.Succeeded);
        Assert.Equal("teacher1", result.Username);
        Assert.Equal("Dr. Maya Chen", result.FullName);
        Assert.Equal("Teacher", result.Role);
        Assert.Null(result.ErrorMessage);
        Assert.Equal(1, verifier.VerifyCount);
        Assert.Equal("stored-hash", verifier.LastPasswordHash);
    }

    [Fact]
    public async Task Student_CorrectCredentials_ReturnsStudentAccount()
    {
        var (useCase, repository, verifier) = CreateSut();
        repository.UsersByUsername["student1"] = new User("student1", "Alex Rivera", UserRole.Student, "stored-hash");
        verifier.Handler = (_, hash, password) => hash == "stored-hash" && password == "Demo@123";

        var result = await useCase.ExecuteAsync(new SignInCommand("student1", "Demo@123"));

        Assert.True(result.Succeeded);
        Assert.Equal("Student", result.Role);
        Assert.Equal("Alex Rivera", result.FullName);
    }

    [Fact]
    public async Task Username_IsTrimmedBeforeLookup()
    {
        var (useCase, repository, verifier) = CreateSut();
        repository.UsersByUsername["teacher1"] = new User("teacher1", "Dr. Maya Chen", UserRole.Teacher, "stored-hash");
        verifier.Handler = (_, _, password) => password == "Demo@123";

        var result = await useCase.ExecuteAsync(new SignInCommand("  teacher1  ", "Demo@123"));

        Assert.True(result.Succeeded);
        Assert.Equal("teacher1", result.Username);
    }

    [Fact]
    public async Task WrongPassword_ReturnsGenericFailureAndDoesNotRevealAccount()
    {
        var (useCase, repository, _) = CreateSut();
        repository.UsersByUsername["teacher1"] = new User("teacher1", "Dr. Maya Chen", UserRole.Teacher, "stored-hash");

        var result = await useCase.ExecuteAsync(new SignInCommand("teacher1", "Wrong@123"));

        Assert.False(result.Succeeded);
        Assert.Equal(SignInResult.InvalidCredentialsMessage, result.ErrorMessage);
        Assert.Equal(string.Empty, result.Username);
        Assert.Equal(string.Empty, result.FullName);
        Assert.Equal(string.Empty, result.Role);
        Assert.Equal(0, result.UserId);
    }

    [Fact]
    public async Task UnknownUsername_ReturnsSameGenericFailureAsWrongPassword()
    {
        var (useCase, repository, _) = CreateSut();
        repository.UsersByUsername["teacher1"] = new User("teacher1", "Dr. Maya Chen", UserRole.Teacher, "stored-hash");

        var wrongPassword = await useCase.ExecuteAsync(new SignInCommand("teacher1", "Wrong@123"));
        var unknownUser = await useCase.ExecuteAsync(new SignInCommand("missing", "Demo@123"));

        Assert.False(unknownUser.Succeeded);
        Assert.Equal(wrongPassword.ErrorMessage, unknownUser.ErrorMessage);
    }

    [Theory]
    [InlineData(null, "Demo@123")]
    [InlineData("", "Demo@123")]
    [InlineData("   ", "Demo@123")]
    [InlineData("teacher1", null)]
    [InlineData("teacher1", "")]
    public async Task BlankUsernameOrPassword_FailsWithoutQueryingRepositoryOrVerifier(string? username, string? password)
    {
        var (useCase, repository, verifier) = CreateSut();

        var result = await useCase.ExecuteAsync(new SignInCommand(username, password));

        Assert.False(result.Succeeded);
        Assert.Equal(SignInResult.InvalidCredentialsMessage, result.ErrorMessage);
        Assert.Equal(0, repository.LookupCount);
        Assert.Equal(0, verifier.VerifyCount);
    }
}
