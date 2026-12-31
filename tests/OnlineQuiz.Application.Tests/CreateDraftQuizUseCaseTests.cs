using OnlineQuiz.Application.Features.Quizzes.CreateDraft;
using OnlineQuiz.Application.Tests.Fakes;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using Xunit;

namespace OnlineQuiz.Application.Tests;

public sealed class CreateDraftQuizUseCaseTests
{
    private static (CreateDraftQuizUseCase UseCase, FakeUserRepository Users, FakeQuizRepository Quizzes) CreateSut()
    {
        var users = new FakeUserRepository();
        var quizzes = new FakeQuizRepository();
        return (new CreateDraftQuizUseCase(users, quizzes), users, quizzes);
    }

    [Fact]
    public async Task Teacher_NormalTitle_CreatesAndPersistsDraftQuiz()
    {
        var (useCase, users, quizzes) = CreateSut();
        users.UsersById[1] = new User("teacher1", "Dr. Maya Chen", UserRole.Teacher, "stored-hash");

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(1, "Week 1 Math Quiz"));

        Assert.True(result.Succeeded);
        Assert.Equal(CreateDraftQuizFailureReason.None, result.FailureReason);
        Assert.Equal(1, result.TeacherId);
        Assert.Equal("Week 1 Math Quiz", result.Title);
        Assert.Equal(QuizStatus.Draft, result.Status);
        Assert.NotNull(result.CreatedAtUtc);
        Assert.Equal(DateTimeKind.Utc, result.CreatedAtUtc.Value.Kind);
        Assert.Null(result.ErrorMessage);

        var persisted = Assert.Single(quizzes.AddedQuizzes);
        Assert.Equal(1, persisted.TeacherId);
        Assert.Equal("Week 1 Math Quiz", persisted.Title);
        Assert.Equal(QuizStatus.Draft, persisted.Status);
        Assert.Null(persisted.PublishedAtUtc);
    }

    [Theory]
    [InlineData("Q", "Q")]
    [InlineData("  Q  ", "Q")]
    [InlineData("  Week 1 Math Quiz  ", "Week 1 Math Quiz")]
    [InlineData("\tAlgebra 101\r\n", "Algebra 101")]
    public async Task Teacher_SingleCharOrPaddedTitle_TrimsAndCreatesDraftQuiz(string rawTitle, string expectedTitle)
    {
        var (useCase, users, quizzes) = CreateSut();
        users.UsersById[7] = new User("teacher7", "Prof. Jordan Lee", UserRole.Teacher, "stored-hash");

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(7, rawTitle));

        Assert.True(result.Succeeded);
        Assert.Equal(CreateDraftQuizFailureReason.None, result.FailureReason);
        Assert.Equal(7, result.TeacherId);
        Assert.Equal(expectedTitle, result.Title);
        Assert.Equal(QuizStatus.Draft, result.Status);

        var persisted = Assert.Single(quizzes.AddedQuizzes);
        Assert.Equal(expectedTitle, persisted.Title);
    }

    [Fact]
    public async Task Teacher_TitleAtMaxLength200_IsAccepted()
    {
        var (useCase, users, quizzes) = CreateSut();
        users.UsersById[1] = new User("teacher1", "Dr. Maya Chen", UserRole.Teacher, "stored-hash");
        var maxTitle = new string('A', CreateDraftQuizUseCase.MaxTitleLength);

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(1, maxTitle));

        Assert.True(result.Succeeded);
        Assert.Equal(maxTitle, result.Title);
        Assert.Equal(1, quizzes.AddCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("     ")]
    [InlineData("\t\r\n")]
    public async Task Teacher_EmptyOrWhitespaceTitle_ReturnsValidationFailureWithZeroWrites(string? invalidTitle)
    {
        var (useCase, users, quizzes) = CreateSut();
        users.UsersById[1] = new User("teacher1", "Dr. Maya Chen", UserRole.Teacher, "stored-hash");

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(1, invalidTitle));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizFailureReason.ValidationFailed, result.FailureReason);
        Assert.Equal(CreateDraftQuizResult.EmptyTitleMessage, result.ErrorMessage);
        Assert.Null(result.QuizId);
        Assert.Null(result.TeacherId);
        Assert.Equal(string.Empty, result.Title);
        Assert.Null(result.Status);
        Assert.Null(result.CreatedAtUtc);
        Assert.Equal(0, quizzes.AddCount);
    }

    [Fact]
    public async Task Teacher_TitleOverMaxLength_ReturnsValidationFailureWithZeroWrites()
    {
        var (useCase, users, quizzes) = CreateSut();
        users.UsersById[1] = new User("teacher1", "Dr. Maya Chen", UserRole.Teacher, "stored-hash");
        var oversizedTitle = new string('B', CreateDraftQuizUseCase.MaxTitleLength + 1);

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(1, oversizedTitle));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizFailureReason.ValidationFailed, result.FailureReason);
        Assert.Equal(CreateDraftQuizResult.TitleTooLongMessage, result.ErrorMessage);
        Assert.Equal(0, quizzes.AddCount);
    }

    [Fact]
    public async Task StudentCaller_ReturnsForbiddenWithZeroWrites()
    {
        var (useCase, users, quizzes) = CreateSut();
        users.UsersById[2] = new User("student1", "Alex Rivera", UserRole.Student, "stored-hash");

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(2, "Forged Student Quiz"));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(CreateDraftQuizResult.ForbiddenMessage, result.ErrorMessage);
        Assert.Null(result.QuizId);
        Assert.Equal(0, quizzes.AddCount);
    }

    [Fact]
    public async Task StudentCaller_WithBlankTitle_StillReturnsForbiddenBeforeValidation()
    {
        var (useCase, users, quizzes) = CreateSut();
        users.UsersById[2] = new User("student1", "Alex Rivera", UserRole.Student, "stored-hash");

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(2, "   "));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(0, quizzes.AddCount);
    }

    [Fact]
    public async Task UnknownUserId_ReturnsForbiddenWithZeroWrites()
    {
        var (useCase, _, quizzes) = CreateSut();

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(999, "Orphan Quiz"));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(CreateDraftQuizResult.ForbiddenMessage, result.ErrorMessage);
        Assert.Equal(0, quizzes.AddCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public async Task NonPositiveTeacherId_ReturnsForbiddenWithoutQueryingRepositories(int invalidTeacherId)
    {
        var (useCase, users, quizzes) = CreateSut();

        var result = await useCase.ExecuteAsync(new CreateDraftQuizCommand(invalidTeacherId, "Valid Title"));

        Assert.False(result.Succeeded);
        Assert.Equal(CreateDraftQuizFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(0, users.FindByIdCount);
        Assert.Equal(0, quizzes.AddCount);
    }

    [Fact]
    public async Task NullCommand_ThrowsArgumentNullException()
    {
        var (useCase, _, _) = CreateSut();

        await Assert.ThrowsAsync<ArgumentNullException>(() => useCase.ExecuteAsync(null!));
    }

    [Fact]
    public void Constructor_WithNullDependencies_ThrowsArgumentNullException()
    {
        var users = new FakeUserRepository();
        var quizzes = new FakeQuizRepository();

        Assert.Throws<ArgumentNullException>(() => new CreateDraftQuizUseCase(null!, quizzes));
        Assert.Throws<ArgumentNullException>(() => new CreateDraftQuizUseCase(users, null!));
    }
}
