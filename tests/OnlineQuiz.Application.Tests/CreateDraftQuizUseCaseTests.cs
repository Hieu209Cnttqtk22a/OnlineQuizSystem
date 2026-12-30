using OnlineQuiz.Application.Features.Quizzes.CreateDraft;
using OnlineQuiz.Application.Tests.Fakes;
using OnlineQuiz.Domain.Enums;
using Xunit;

namespace OnlineQuiz.Application.Tests;

public class CreateDraftQuizUseCaseTests
{
    private static (CreateDraftQuizUseCase UseCase, FakeQuizRepository Repository) CreateSut(FakeCurrentUser currentUser)
    {
        var repository = new FakeQuizRepository();
        return (new CreateDraftQuizUseCase(repository, currentUser), repository);
    }

    [Fact]
    public async Task Teacher_WithNormalTitle_CreatesDraftForCurrentUser()
    {
        var (useCase, repository) = CreateSut(FakeCurrentUser.Teacher(userId: 7));

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand("Week 1 Math Quiz"));

        Assert.True(result.Succeeded);
        Assert.Equal(41, result.QuizId);
        Assert.Equal(CreateDraftQuizError.None, result.Error);
        Assert.Null(result.ErrorMessage);

        var saved = Assert.Single(repository.AddedQuizzes);
        Assert.Equal("Week 1 Math Quiz", saved.Title);
        Assert.Equal(7, saved.TeacherId);
        Assert.Equal(QuizStatus.Draft, saved.Status);
    }

    [Fact]
    public async Task Teacher_WithSingleCharacterTitle_IsAccepted()
    {
        var (useCase, repository) = CreateSut(FakeCurrentUser.Teacher());

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand("Q"));

        Assert.True(result.Succeeded);
        Assert.Equal("Q", Assert.Single(repository.AddedQuizzes).Title);
    }

    [Fact]
    public async Task Title_IsTrimmedBeforeValidationAndPersistence()
    {
        var (useCase, repository) = CreateSut(FakeCurrentUser.Teacher());

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand("  Week 1 Math Quiz  "));

        Assert.True(result.Succeeded);
        Assert.Equal("Week 1 Math Quiz", Assert.Single(repository.AddedQuizzes).Title);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\t\r\n")]
    public async Task BlankOrWhitespaceTitle_IsRejectedWithNoWrite(string? title)
    {
        var (useCase, repository) = CreateSut(FakeCurrentUser.Teacher());

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(title));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizError.Validation, result.Error);
        Assert.Equal("Enter a quiz title.", result.ErrorMessage);
        Assert.Null(result.QuizId);
        Assert.Empty(repository.AddedQuizzes);
    }

    [Fact]
    public async Task TitleLongerThanMaximum_IsRejectedWithNoWrite()
    {
        var (useCase, repository) = CreateSut(FakeCurrentUser.Teacher());

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(new string('a', 121)));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizError.Validation, result.Error);
        Assert.Equal("Quiz title must be 120 characters or fewer.", result.ErrorMessage);
        Assert.Empty(repository.AddedQuizzes);
    }

    [Fact]
    public async Task TitleOfExactlyMaximumLength_AfterTrim_IsAccepted()
    {
        var (useCase, repository) = CreateSut(FakeCurrentUser.Teacher());
        var paddedTitle = "  " + new string('a', 120) + "  ";

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(paddedTitle));

        Assert.True(result.Succeeded);
        Assert.Equal(120, Assert.Single(repository.AddedQuizzes).Title.Length);
    }

    [Fact]
    public async Task Student_IsForbiddenWithNoWrite()
    {
        var (useCase, repository) = CreateSut(FakeCurrentUser.Student(userId: 7));

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand("Student Quiz"));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizError.Forbidden, result.Error);
        Assert.Null(result.QuizId);
        Assert.Empty(repository.AddedQuizzes);
    }

    [Fact]
    public async Task AnonymousUser_IsForbiddenWithNoWrite()
    {
        var (useCase, repository) = CreateSut(FakeCurrentUser.Anonymous());

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand("Valid Title"));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizError.Forbidden, result.Error);
        Assert.Empty(repository.AddedQuizzes);
    }

    [Fact]
    public async Task UnexpectedRole_IsForbiddenWithNoWrite()
    {
        var currentUser = new FakeCurrentUser
        {
            IsAuthenticated = true,
            UserId = 7,
            Username = "admin",
            Role = "Admin"
        };
        var (useCase, repository) = CreateSut(currentUser);

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand("Valid Title"));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizError.Forbidden, result.Error);
        Assert.Empty(repository.AddedQuizzes);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0)]
    [InlineData(-5)]
    public async Task TeacherWithoutValidUserId_IsForbiddenWithNoWrite(int? userId)
    {
        var currentUser = new FakeCurrentUser
        {
            IsAuthenticated = true,
            UserId = userId,
            Username = "teacher1",
            Role = "Teacher"
        };
        var (useCase, repository) = CreateSut(currentUser);

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand("Valid Title"));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizError.Forbidden, result.Error);
        Assert.Empty(repository.AddedQuizzes);
    }
}
