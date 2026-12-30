using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using Xunit;

namespace OnlineQuiz.Domain.Tests;

public sealed class UserTests
{
    [Fact]
    public void Constructor_TrimsUsernameAndFullName()
    {
        var user = new User("  teacher1  ", "  Dr. Maya Chen  ", UserRole.Teacher, "hash");

        Assert.Equal("teacher1", user.Username);
        Assert.Equal("Dr. Maya Chen", user.FullName);
        Assert.Equal(UserRole.Teacher, user.Role);
        Assert.Equal("hash", user.PasswordHash);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("ab")]
    [InlineData("  ab  ")]
    public void Constructor_RejectsUsernameShorterThanThreeCharactersAfterTrim(string? username)
    {
        Assert.Throws<ArgumentException>(() =>
            new User(username!, "Valid Name", UserRole.Student, "hash"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsBlankFullName(string? fullName)
    {
        Assert.Throws<ArgumentException>(() =>
            new User("student1", fullName!, UserRole.Student, "hash"));
    }

    [Fact]
    public void Constructor_RejectsUndefinedRole()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new User("student1", "Alex Rivera", (UserRole)99, "hash"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void Constructor_RejectsMissingPasswordHash(string? passwordHash)
    {
        Assert.Throws<ArgumentException>(() =>
            new User("student1", "Alex Rivera", UserRole.Student, passwordHash!));
    }
}
