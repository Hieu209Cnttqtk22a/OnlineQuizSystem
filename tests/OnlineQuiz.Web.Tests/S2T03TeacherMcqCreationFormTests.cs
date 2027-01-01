using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S2T03TeacherMcqCreationFormTests
{
    [Fact]
    public async Task TeacherAddsValid4OptionMcq_PersistsQuestionAndSingleCorrectKey()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var getResponse = await teacherClient.GetAsync("/Teacher/Edit/3");
        var getHtml = await getResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Contains("Cell Biology Fundamentals", getHtml);
        Assert.Contains("Add multiple-choice question", getHtml);

        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(getHtml);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Stem"] = "Which organelle produces most ATP?",
            ["Input.OptionA"] = "Nucleus",
            ["Input.OptionB"] = "Mitochondrion",
            ["Input.OptionC"] = "Golgi apparatus",
            ["Input.OptionD"] = "Ribosome",
            ["Input.CorrectLabel"] = "B"
        });

        var postResponse = await teacherClient.PostAsync("/Teacher/Edit/3", form);
        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);
        Assert.Equal("/Teacher/Edit/3", postResponse.Headers.Location?.ToString());

        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var quiz = Assert.Single(store.Quizzes, q => q.QuizId == 3);
        var question = Assert.Single(quiz.Questions);
        Assert.Equal("Which organelle produces most ATP?", question.Stem);
        Assert.Equal(4, question.Choices.Count);
        Assert.Single(question.Choices, c => c.IsCorrect && c.Label == "B" && c.ChoiceText == "Mitochondrion");
    }

    [Theory]
    [InlineData("", "A", "B", "C", "D", "A")]
    [InlineData("Valid stem", "A", "", "C", "D", "A")]
    [InlineData("Valid stem", "A", "B", "C", "D", "")]
    [InlineData("Valid stem", "A", "B", "C", "D", "E")]
    public async Task TeacherAddsInvalidMcq_ShowsValidationError_AndWritesZeroQuestions(
        string stem,
        string optA,
        string optB,
        string optC,
        string optD,
        string correctLabel)
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var initialQuestions = store.Quizzes.Single(q => q.QuizId == 3).Questions.Count;

        var getHtml = await teacherClient.GetStringAsync("/Teacher/Edit/3");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(getHtml);

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Stem"] = stem,
            ["Input.OptionA"] = optA,
            ["Input.OptionB"] = optB,
            ["Input.OptionC"] = optC,
            ["Input.OptionD"] = optD,
            ["Input.CorrectLabel"] = correctLabel
        });

        var postResponse = await teacherClient.PostAsync("/Teacher/Edit/3", form);
        var postHtml = await postResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
        Assert.Contains("Enter a question prompt, fill in all four options", postHtml);
        Assert.Equal(initialQuestions, store.Quizzes.Single(q => q.QuizId == 3).Questions.Count);
    }

    [Fact]
    public async Task TeacherPostAddMcqToPublishedQuiz_Returns409Conflict_AndWritesNothing()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var initialQuestions = store.Quizzes.Single(q => q.QuizId == 1).Questions.Count;

        // Obtain a valid antiforgery token from a Draft edit page on the same authenticated client
        var draftHtml = await teacherClient.GetStringAsync("/Teacher/Edit/3");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(draftHtml);

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Stem"] = "Forged question on published quiz",
            ["Input.OptionA"] = "A",
            ["Input.OptionB"] = "B",
            ["Input.OptionC"] = "C",
            ["Input.OptionD"] = "D",
            ["Input.CorrectLabel"] = "A"
        });

        var postResponse = await teacherClient.PostAsync("/Teacher/Edit/1", form);

        Assert.Equal(HttpStatusCode.Conflict, postResponse.StatusCode);
        Assert.Equal(initialQuestions, store.Quizzes.Single(q => q.QuizId == 1).Questions.Count);
    }

    [Fact]
    public async Task ForeignTeacherAccessingAnotherTeachersQuizEdit_ReturnsSanitized404()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacher1Client = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await teacher1Client.GetAsync("/Teacher/Edit/4");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.DoesNotContain("Teacher Two Private Draft", html);
    }

    [Fact]
    public async Task StudentDirectPostToTeacherEdit_ReturnsHttp403_AndZeroWrites()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var initialQuestions = store.Quizzes.Single(q => q.QuizId == 3).Questions.Count;

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Stem"] = "Student forged question",
            ["Input.OptionA"] = "A",
            ["Input.OptionB"] = "B",
            ["Input.OptionC"] = "C",
            ["Input.OptionD"] = "D",
            ["Input.CorrectLabel"] = "A"
        });

        var response = await studentClient.PostAsync("/Teacher/Edit/3", form);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        Assert.Equal(initialQuestions, store.Quizzes.Single(q => q.QuizId == 3).Questions.Count);
    }
}
