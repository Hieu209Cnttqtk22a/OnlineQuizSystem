using OnlineQuiz.Application.Features.Quizzes.AddQuestion;
using OnlineQuiz.Application.Tests.Fakes;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using Xunit;

namespace OnlineQuiz.Application.Tests;

public sealed class AddQuestionUseCaseTests
{
    private const int TeacherId = 1;
    private const int QuizId = 10;

    private static (AddQuestionUseCase UseCase, FakeUserRepository Users, FakeTeacherQuizOwnershipGuard Guard, FakeQuestionChoiceRepository Questions) CreateSut()
    {
        var users = new FakeUserRepository();
        var guard = new FakeTeacherQuizOwnershipGuard();
        var questions = new FakeQuestionChoiceRepository();
        return (new AddQuestionUseCase(users, guard, questions), users, guard, questions);
    }

    private static void SeedTeacher(FakeUserRepository users, int teacherId = TeacherId)
        => users.UsersById[teacherId] = new User($"teacher{teacherId}", "Dr. Maya Chen", UserRole.Teacher, "stored-hash");

    private static Quiz CreateQuiz(int quizId = QuizId, int teacherId = TeacherId, QuizStatus status = QuizStatus.Draft)
    {
        var quiz = Quiz.CreateDraft(teacherId, $"Quiz {quizId}");
        typeof(Quiz).GetProperty(nameof(Quiz.QuizId))!.SetValue(quiz, quizId);
        if (status != QuizStatus.Draft)
        {
            typeof(Quiz).GetProperty(nameof(Quiz.Status))!.SetValue(quiz, status);
        }

        return quiz;
    }

    private static AddQuestionCommand ValidCommand(ChoiceLabel correctLabel = ChoiceLabel.B)
        => new(
            TeacherId,
            QuizId,
            "  Solve 2x + 5 = 13.  ",
            "  3  ",
            "  4  ",
            "  6  ",
            "  9  ",
            correctLabel);

    [Fact]
    public async Task OwnerTeacher_ValidFourChoiceQuestion_PersistsQuestionWithSingleCorrectKey()
    {
        var (useCase, users, guard, questions) = CreateSut();
        SeedTeacher(users);
        guard.QuizzesById[QuizId] = CreateQuiz();

        var result = await useCase.ExecuteAsync(ValidCommand());

        Assert.True(result.Succeeded);
        Assert.Equal(AddQuestionFailureReason.None, result.FailureReason);
        Assert.Equal(QuizId, result.QuizId);
        Assert.Equal(1, result.QuestionNo);
        Assert.Equal("Solve 2x + 5 = 13.", result.Stem);
        Assert.Null(result.ErrorMessage);

        var persisted = Assert.Single(questions.AddedQuestions);
        Assert.Equal(QuizId, persisted.QuizId);
        Assert.Equal(1, persisted.QuestionNo);
        Assert.Equal("Solve 2x + 5 = 13.", persisted.Stem);
        Assert.Equal(4, persisted.Choices.Count);
        Assert.Equal(
            new[] { ChoiceLabel.A, ChoiceLabel.B, ChoiceLabel.C, ChoiceLabel.D },
            persisted.Choices.Select(choice => choice.Label));
        Assert.Equal(
            new[] { "3", "4", "6", "9" },
            persisted.Choices.Select(choice => choice.ChoiceText));
        var correctChoice = Assert.Single(persisted.Choices, choice => choice.IsCorrect);
        Assert.Equal(ChoiceLabel.B, correctChoice.Label);
    }

    [Theory]
    [InlineData(ChoiceLabel.A)]
    [InlineData(ChoiceLabel.B)]
    [InlineData(ChoiceLabel.C)]
    [InlineData(ChoiceLabel.D)]
    public async Task OwnerTeacher_EachCorrectLabel_MarksExactlyThatChoiceCorrect(ChoiceLabel correctLabel)
    {
        var (useCase, users, guard, questions) = CreateSut();
        SeedTeacher(users);
        guard.QuizzesById[QuizId] = CreateQuiz();

        var result = await useCase.ExecuteAsync(ValidCommand(correctLabel));

        Assert.True(result.Succeeded);
        var persisted = Assert.Single(questions.AddedQuestions);
        var correctChoice = Assert.Single(persisted.Choices, choice => choice.IsCorrect);
        Assert.Equal(correctLabel, correctChoice.Label);
        Assert.Equal(1, persisted.Choices.Count(choice => choice.IsCorrect));
    }

    [Fact]
    public async Task OwnerTeacher_SecondQuestion_AssignsNextQuestionNumber()
    {
        var (useCase, users, guard, questions) = CreateSut();
        SeedTeacher(users);
        guard.QuizzesById[QuizId] = CreateQuiz();

        var first = await useCase.ExecuteAsync(ValidCommand());
        var second = await useCase.ExecuteAsync(ValidCommand(ChoiceLabel.C) with { Stem = "Second question" });

        Assert.True(first.Succeeded);
        Assert.Equal(1, first.QuestionNo);
        Assert.True(second.Succeeded);
        Assert.Equal(2, second.QuestionNo);
        Assert.Equal(2, questions.AddCount);
        Assert.Equal(new[] { 1, 2 }, questions.AddedQuestions.Select(question => question.QuestionNo));
    }

    [Fact]
    public async Task StudentCaller_ReturnsForbiddenWithZeroWrites()
    {
        var (useCase, users, _, questions) = CreateSut();
        users.UsersById[2] = new User("student1", "Alex Rivera", UserRole.Student, "stored-hash");

        var result = await useCase.ExecuteAsync(new AddQuestionCommand(
            2, QuizId, "Forged question", "A", "B", "C", "D", ChoiceLabel.A));

        Assert.False(result.Succeeded);
        Assert.Equal(AddQuestionFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(AddQuestionResult.ForbiddenMessage, result.ErrorMessage);
        Assert.Null(result.QuestionId);
        Assert.Equal(0, questions.AddCount);
        Assert.Equal(0, questions.GetNextQuestionNoCount);
    }

    [Fact]
    public async Task StudentCaller_WithInvalidInput_StillReturnsForbiddenBeforeValidation()
    {
        var (useCase, users, guard, questions) = CreateSut();
        users.UsersById[2] = new User("student1", "Alex Rivera", UserRole.Student, "stored-hash");

        var result = await useCase.ExecuteAsync(new AddQuestionCommand(
            2, QuizId, "   ", "", "", "", "", null));

        Assert.False(result.Succeeded);
        Assert.Equal(AddQuestionFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(0, guard.EnsureCount);
        Assert.Equal(0, questions.AddCount);
    }

    [Fact]
    public async Task UnknownCallerId_ReturnsForbiddenWithZeroWrites()
    {
        var (useCase, _, _, questions) = CreateSut();

        var result = await useCase.ExecuteAsync(ValidCommand() with { TeacherId = 999 });

        Assert.False(result.Succeeded);
        Assert.Equal(AddQuestionFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(AddQuestionResult.ForbiddenMessage, result.ErrorMessage);
        Assert.Equal(0, questions.AddCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public async Task NonPositiveTeacherId_ReturnsForbiddenWithoutQueryingRepositories(int invalidTeacherId)
    {
        var (useCase, users, guard, questions) = CreateSut();

        var result = await useCase.ExecuteAsync(ValidCommand() with { TeacherId = invalidTeacherId });

        Assert.False(result.Succeeded);
        Assert.Equal(AddQuestionFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(0, users.FindByIdCount);
        Assert.Equal(0, guard.EnsureCount);
        Assert.Equal(0, questions.AddCount);
    }

    [Fact]
    public async Task Teacher_QuizOwnedByAnotherTeacher_ReturnsForbiddenWithZeroWrites()
    {
        var (useCase, users, guard, questions) = CreateSut();
        SeedTeacher(users, teacherId: 2);
        guard.QuizzesById[QuizId] = CreateQuiz(teacherId: TeacherId);

        var result = await useCase.ExecuteAsync(ValidCommand() with { TeacherId = 2 });

        Assert.False(result.Succeeded);
        Assert.Equal(AddQuestionFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(AddQuestionResult.ForbiddenMessage, result.ErrorMessage);
        Assert.Equal(0, questions.AddCount);
        Assert.Equal(0, questions.GetNextQuestionNoCount);
    }

    [Fact]
    public async Task Teacher_UnknownQuiz_ReturnsQuizNotFoundWithZeroWrites()
    {
        var (useCase, users, guard, questions) = CreateSut();
        SeedTeacher(users);

        var result = await useCase.ExecuteAsync(ValidCommand());

        Assert.False(result.Succeeded);
        Assert.Equal(AddQuestionFailureReason.QuizNotFound, result.FailureReason);
        Assert.Equal(AddQuestionResult.QuizNotFoundMessage, result.ErrorMessage);
        Assert.Equal(1, guard.EnsureCount);
        Assert.Equal(0, guard.FindCount);
        Assert.Equal(0, questions.AddCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-50)]
    public async Task NonPositiveQuizId_ReturnsQuizNotFoundWithoutQueryingGuardOrRepository(int invalidQuizId)
    {
        var (useCase, users, guard, questions) = CreateSut();
        SeedTeacher(users);

        var result = await useCase.ExecuteAsync(ValidCommand() with { QuizId = invalidQuizId });

        Assert.False(result.Succeeded);
        Assert.Equal(AddQuestionFailureReason.QuizNotFound, result.FailureReason);
        Assert.Equal(0, guard.EnsureCount);
        Assert.Equal(0, questions.AddCount);
    }

    [Fact]
    public async Task Teacher_PublishedQuiz_ReturnsQuizNotDraftWithZeroWrites()
    {
        var (useCase, users, guard, questions) = CreateSut();
        SeedTeacher(users);
        guard.QuizzesById[QuizId] = CreateQuiz(status: QuizStatus.Published);

        var result = await useCase.ExecuteAsync(ValidCommand());

        Assert.False(result.Succeeded);
        Assert.Equal(AddQuestionFailureReason.QuizNotDraft, result.FailureReason);
        Assert.Equal(AddQuestionResult.QuizNotDraftMessage, result.ErrorMessage);
        Assert.Equal(0, questions.AddCount);
        Assert.Equal(0, questions.GetNextQuestionNoCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("     ")]
    [InlineData("\t\r\n")]
    public async Task Teacher_EmptyOrWhitespaceStem_ReturnsValidationFailureWithZeroWrites(string? invalidStem)
    {
        var (useCase, users, guard, questions) = CreateSut();
        SeedTeacher(users);
        guard.QuizzesById[QuizId] = CreateQuiz();

        var result = await useCase.ExecuteAsync(ValidCommand() with { Stem = invalidStem });

        Assert.False(result.Succeeded);
        Assert.Equal(AddQuestionFailureReason.ValidationFailed, result.FailureReason);
        Assert.Equal(AddQuestionResult.EmptyStemMessage, result.ErrorMessage);
        Assert.Null(result.QuestionId);
        Assert.Equal(0, questions.AddCount);
        Assert.Equal(0, questions.GetNextQuestionNoCount);
    }

    [Theory]
    [InlineData(ChoiceLabel.A)]
    [InlineData(ChoiceLabel.B)]
    [InlineData(ChoiceLabel.C)]
    [InlineData(ChoiceLabel.D)]
    public async Task Teacher_BlankChoiceText_ReturnsFieldSpecificValidationFailureWithZeroWrites(ChoiceLabel blankLabel)
    {
        var (useCase, users, guard, questions) = CreateSut();
        SeedTeacher(users);
        guard.QuizzesById[QuizId] = CreateQuiz();

        var command = ValidCommand() with
        {
            ChoiceAText = blankLabel == ChoiceLabel.A ? "   " : "3",
            ChoiceBText = blankLabel == ChoiceLabel.B ? "" : "4",
            ChoiceCText = blankLabel == ChoiceLabel.C ? "\t" : "6",
            ChoiceDText = blankLabel == ChoiceLabel.D ? null : "9"
        };

        var result = await useCase.ExecuteAsync(command);

        Assert.False(result.Succeeded);
        Assert.Equal(AddQuestionFailureReason.ValidationFailed, result.FailureReason);
        Assert.Equal(AddQuestionResult.ChoiceTextMessage(blankLabel), result.ErrorMessage);
        Assert.Equal(0, questions.AddCount);
        Assert.Equal(0, questions.GetNextQuestionNoCount);
    }

    [Theory]
    [InlineData(null)]
    [InlineData((ChoiceLabel)0)]
    [InlineData((ChoiceLabel)99)]
    public async Task Teacher_MissingOrInvalidCorrectLabel_ReturnsValidationFailureWithZeroWrites(ChoiceLabel? invalidCorrectLabel)
    {
        var (useCase, users, guard, questions) = CreateSut();
        SeedTeacher(users);
        guard.QuizzesById[QuizId] = CreateQuiz();

        var result = await useCase.ExecuteAsync(ValidCommand() with { CorrectLabel = invalidCorrectLabel });

        Assert.False(result.Succeeded);
        Assert.Equal(AddQuestionFailureReason.ValidationFailed, result.FailureReason);
        Assert.Equal(AddQuestionResult.CorrectLabelMessage, result.ErrorMessage);
        Assert.Equal(0, questions.AddCount);
        Assert.Equal(0, questions.GetNextQuestionNoCount);
    }

    [Fact]
    public async Task NullCommand_ThrowsArgumentNullException()
    {
        var (useCase, _, _, _) = CreateSut();

        await Assert.ThrowsAsync<ArgumentNullException>(() => useCase.ExecuteAsync(null!));
    }

    [Fact]
    public void Constructor_WithNullDependencies_ThrowsArgumentNullException()
    {
        var users = new FakeUserRepository();
        var guard = new FakeTeacherQuizOwnershipGuard();
        var questions = new FakeQuestionChoiceRepository();

        Assert.Throws<ArgumentNullException>(() => new AddQuestionUseCase(null!, guard, questions));
        Assert.Throws<ArgumentNullException>(() => new AddQuestionUseCase(users, null!, questions));
        Assert.Throws<ArgumentNullException>(() => new AddQuestionUseCase(users, guard, null!));
    }
}
