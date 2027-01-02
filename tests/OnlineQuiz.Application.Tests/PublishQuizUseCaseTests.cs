using System.Reflection;
using OnlineQuiz.Application.Features.Quizzes.Publish;
using OnlineQuiz.Application.Tests.Fakes;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using Xunit;

namespace OnlineQuiz.Application.Tests;

public sealed class PublishQuizUseCaseTests
{
    private const int TeacherId = 1;
    private const int QuizId = 20;

    private static (PublishQuizUseCase UseCase, FakeUserRepository Users, FakeQuizPublishRepository Quizzes) CreateSut()
    {
        var users = new FakeUserRepository();
        var quizzes = new FakeQuizPublishRepository();
        return (new PublishQuizUseCase(users, quizzes), users, quizzes);
    }

    private static void SeedTeacher(FakeUserRepository users, int teacherId = TeacherId)
        => users.UsersById[teacherId] = new User($"teacher{teacherId}", "Dr. Maya Chen", UserRole.Teacher, "stored-hash");

    private static Question CompleteQuestion(int questionNo, ChoiceLabel correctLabel = ChoiceLabel.A)
        => Question.CreateWithFourChoices(
            1,
            questionNo,
            $"Question {questionNo}",
            [
                Choice.Create(ChoiceLabel.A, "Alpha", correctLabel == ChoiceLabel.A),
                Choice.Create(ChoiceLabel.B, "Beta", correctLabel == ChoiceLabel.B),
                Choice.Create(ChoiceLabel.C, "Gamma", correctLabel == ChoiceLabel.C),
                Choice.Create(ChoiceLabel.D, "Delta", correctLabel == ChoiceLabel.D)
            ]);

    private static Question IncompleteQuestion(int questionNo)
    {
        var question = Question.Create(1, questionNo, $"Question {questionNo}");
        question.AddChoice(Choice.Create(ChoiceLabel.A, "Alpha", true));
        question.AddChoice(Choice.Create(ChoiceLabel.B, "Beta", false));
        question.AddChoice(Choice.Create(ChoiceLabel.C, "Gamma", false));
        return question;
    }

    private static Question QuestionWithoutCorrectChoice(int questionNo)
    {
        var question = Question.Create(1, questionNo, $"Question {questionNo}");
        question.AddChoice(Choice.Create(ChoiceLabel.A, "Alpha", false));
        question.AddChoice(Choice.Create(ChoiceLabel.B, "Beta", false));
        question.AddChoice(Choice.Create(ChoiceLabel.C, "Gamma", false));
        question.AddChoice(Choice.Create(ChoiceLabel.D, "Delta", false));
        return question;
    }

    private static Quiz CreateQuiz(
        int quizId = QuizId,
        int teacherId = TeacherId,
        string title = "Week 1 Math Quiz",
        params Question[] questions)
    {
        var quiz = Quiz.CreateDraft(teacherId, title);
        typeof(Quiz).GetProperty(nameof(Quiz.QuizId))!.SetValue(quiz, quizId);

        if (questions.Length > 0)
        {
            var field = typeof(Quiz).GetField("_questions", BindingFlags.Instance | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException("Quiz._questions field was not found.");
            var list = (List<Question>)field.GetValue(quiz)!;
            list.AddRange(questions);
        }

        return quiz;
    }

    [Fact]
    public async Task OwnerTeacher_ValidDraftQuiz_PublishesAndPersistsTransition()
    {
        var (useCase, users, quizzes) = CreateSut();
        SeedTeacher(users);
        quizzes.QuizzesById[QuizId] = CreateQuiz(questions: [CompleteQuestion(1, ChoiceLabel.C)]);

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(TeacherId, QuizId));

        Assert.True(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.None, result.FailureReason);
        Assert.Equal(QuizId, result.QuizId);
        Assert.Equal("Week 1 Math Quiz", result.Title);
        Assert.Equal(QuizStatus.Published, result.Status);
        Assert.NotNull(result.PublishedAtUtc);
        Assert.Equal(DateTimeKind.Utc, result.PublishedAtUtc!.Value.Kind);
        Assert.Null(result.ErrorMessage);

        Assert.Equal(1, quizzes.MarkPublishedCount);
        Assert.Equal(TeacherId, quizzes.LastTeacherId);
        Assert.Equal(QuizId, quizzes.LastQuizId);
        Assert.Equal(result.PublishedAtUtc, quizzes.LastPublishedAtUtc);
    }

    [Fact]
    public async Task OwnerTeacher_EmptyDraftQuiz_ReturnsInvalidQuizWithZeroWrites()
    {
        var (useCase, users, quizzes) = CreateSut();
        SeedTeacher(users);
        quizzes.QuizzesById[QuizId] = CreateQuiz();

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(TeacherId, QuizId));

        Assert.False(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.InvalidQuiz, result.FailureReason);
        Assert.Contains("at least 1 complete question", result.ErrorMessage);
        Assert.Null(result.QuizId);
        Assert.Null(result.Status);
        Assert.Null(result.PublishedAtUtc);
        Assert.Equal(0, quizzes.MarkPublishedCount);
    }

    [Fact]
    public async Task OwnerTeacher_IncompleteQuestion_ReturnsInvalidQuizWithZeroWrites()
    {
        var (useCase, users, quizzes) = CreateSut();
        SeedTeacher(users);
        quizzes.QuizzesById[QuizId] = CreateQuiz(questions: [IncompleteQuestion(1)]);

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(TeacherId, QuizId));

        Assert.False(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.InvalidQuiz, result.FailureReason);
        Assert.Contains("exactly 4 choices", result.ErrorMessage);
        Assert.Equal(0, quizzes.MarkPublishedCount);
    }

    [Fact]
    public async Task OwnerTeacher_QuestionWithoutCorrectChoice_ReturnsInvalidQuizWithZeroWrites()
    {
        var (useCase, users, quizzes) = CreateSut();
        SeedTeacher(users);
        quizzes.QuizzesById[QuizId] = CreateQuiz(questions: [QuestionWithoutCorrectChoice(1)]);

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(TeacherId, QuizId));

        Assert.False(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.InvalidQuiz, result.FailureReason);
        Assert.Contains("exactly 1 correct choice", result.ErrorMessage);
        Assert.Equal(0, quizzes.MarkPublishedCount);
    }

    [Fact]
    public async Task StudentCaller_ReturnsForbiddenWithZeroWrites()
    {
        var (useCase, users, quizzes) = CreateSut();
        users.UsersById[2] = new User("student1", "Alex Rivera", UserRole.Student, "stored-hash");
        quizzes.QuizzesById[QuizId] = CreateQuiz(questions: [CompleteQuestion(1)]);

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(2, QuizId));

        Assert.False(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(PublishQuizResult.ForbiddenMessage, result.ErrorMessage);
        Assert.Equal(0, quizzes.GetCount);
        Assert.Equal(0, quizzes.MarkPublishedCount);
    }

    [Fact]
    public async Task UnknownCallerId_ReturnsForbiddenWithZeroWrites()
    {
        var (useCase, _, quizzes) = CreateSut();

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(999, QuizId));

        Assert.False(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(PublishQuizResult.ForbiddenMessage, result.ErrorMessage);
        Assert.Equal(0, quizzes.GetCount);
        Assert.Equal(0, quizzes.MarkPublishedCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public async Task NonPositiveTeacherId_ReturnsForbiddenWithoutQueryingRepositories(int invalidTeacherId)
    {
        var (useCase, users, quizzes) = CreateSut();

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(invalidTeacherId, QuizId));

        Assert.False(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(0, users.FindByIdCount);
        Assert.Equal(0, quizzes.GetCount);
        Assert.Equal(0, quizzes.MarkPublishedCount);
    }

    [Fact]
    public async Task Teacher_QuizOwnedByAnotherTeacher_ReturnsForbiddenWithZeroWrites()
    {
        var (useCase, users, quizzes) = CreateSut();
        SeedTeacher(users, teacherId: 2);
        quizzes.QuizzesById[QuizId] = CreateQuiz(teacherId: TeacherId, questions: [CompleteQuestion(1)]);

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(2, QuizId));

        Assert.False(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.Forbidden, result.FailureReason);
        Assert.Equal(PublishQuizResult.ForbiddenMessage, result.ErrorMessage);
        Assert.Equal(0, quizzes.MarkPublishedCount);
    }

    [Fact]
    public async Task Teacher_UnknownQuiz_ReturnsQuizNotFoundWithZeroWrites()
    {
        var (useCase, users, quizzes) = CreateSut();
        SeedTeacher(users);

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(TeacherId, QuizId));

        Assert.False(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.QuizNotFound, result.FailureReason);
        Assert.Equal(PublishQuizResult.QuizNotFoundMessage, result.ErrorMessage);
        Assert.Equal(0, quizzes.MarkPublishedCount);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-50)]
    public async Task NonPositiveQuizId_ReturnsQuizNotFoundWithoutQueryingRepository(int invalidQuizId)
    {
        var (useCase, users, quizzes) = CreateSut();
        SeedTeacher(users);

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(TeacherId, invalidQuizId));

        Assert.False(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.QuizNotFound, result.FailureReason);
        Assert.Equal(0, quizzes.GetCount);
        Assert.Equal(0, quizzes.MarkPublishedCount);
    }

    [Fact]
    public async Task Teacher_QuizAlreadyPublished_ReturnsAlreadyPublishedWithZeroWrites()
    {
        var (useCase, users, quizzes) = CreateSut();
        SeedTeacher(users);
        var quiz = CreateQuiz(questions: [CompleteQuestion(1)]);
        var originalPublishedAt = new DateTime(2027, 1, 1, 9, 0, 0, DateTimeKind.Utc);
        quiz.Publish(originalPublishedAt);
        quizzes.QuizzesById[QuizId] = quiz;

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(TeacherId, QuizId));

        Assert.False(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.AlreadyPublished, result.FailureReason);
        Assert.Equal(PublishQuizResult.AlreadyPublishedMessage, result.ErrorMessage);
        Assert.Equal(0, quizzes.MarkPublishedCount);
        Assert.Equal(originalPublishedAt, quiz.PublishedAtUtc);
    }

    [Fact]
    public async Task Teacher_ConcurrentPublishRace_ReturnsAlreadyPublished()
    {
        var (useCase, users, quizzes) = CreateSut();
        SeedTeacher(users);
        quizzes.QuizzesById[QuizId] = CreateQuiz(questions: [CompleteQuestion(1)]);
        quizzes.MarkPublishedResult = false;

        var result = await useCase.ExecuteAsync(new PublishQuizCommand(TeacherId, QuizId));

        Assert.False(result.Succeeded);
        Assert.Equal(PublishQuizFailureReason.AlreadyPublished, result.FailureReason);
        Assert.Equal(PublishQuizResult.AlreadyPublishedMessage, result.ErrorMessage);
        Assert.Equal(1, quizzes.MarkPublishedCount);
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
        var quizzes = new FakeQuizPublishRepository();

        Assert.Throws<ArgumentNullException>(() => new PublishQuizUseCase(null!, quizzes));
        Assert.Throws<ArgumentNullException>(() => new PublishQuizUseCase(users, null!));
    }
}
