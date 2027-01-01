using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S5T03TeacherDraftQuestionEditFormTests
{
    [Fact]
    public async Task TeacherEditsDraftQuestionStemChoicesAndKey_PersistsAtomicallyWithSingleKey()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();

        // Quiz 2 ("Q") is Draft and has Question 6 (3 choices currently, key = B)
        var targetQuestion = store.Quizzes.Single(q => q.QuizId == 2).Questions.Single();

        var getResponse = await teacherClient.GetAsync($"/Teacher/Edit/2/Question/{targetQuestion.QuestionId}");
        var getHtml = await getResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Contains("Which organelle produces most ATP", getHtml);

        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(getHtml);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Stem"] = "Revised: Where is cellular ATP primarily generated?",
            ["Input.OptionA"] = "Nucleus",
            ["Input.OptionB"] = "Ribosome",
            ["Input.OptionC"] = "Golgi apparatus",
            ["Input.OptionD"] = "Mitochondrion",
            ["Input.CorrectLabel"] = "D"
        });

        var postResponse = await teacherClient.PostAsync($"/Teacher/Edit/2/Question/{targetQuestion.QuestionId}", form);
        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);
        Assert.Equal("/Teacher/Edit/2", postResponse.Headers.Location?.ToString());

        Assert.Equal("Revised: Where is cellular ATP primarily generated?", targetQuestion.Stem);
        Assert.Equal(4, targetQuestion.Choices.Count);
        var correctChoice = Assert.Single(targetQuestion.Choices, c => c.IsCorrect);
        Assert.Equal("D", correctChoice.Label);
        Assert.Equal("Mitochondrion", correctChoice.ChoiceText);
    }

    [Fact]
    public async Task TeacherEditsDraftQuestionWithInvalidInputs_ShowsValidationAndKeepsOriginalData()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var targetQuestion = store.Quizzes.Single(q => q.QuizId == 2).Questions.Single();
        var originalStem = targetQuestion.Stem;

        var getHtml = await teacherClient.GetStringAsync($"/Teacher/Edit/2/Question/{targetQuestion.QuestionId}");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(getHtml);

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Stem"] = "   ",
            ["Input.OptionA"] = "A",
            ["Input.OptionB"] = "B",
            ["Input.OptionC"] = "",
            ["Input.OptionD"] = "D",
            ["Input.CorrectLabel"] = "Z"
        });

        var postResponse = await teacherClient.PostAsync($"/Teacher/Edit/2/Question/{targetQuestion.QuestionId}", form);
        var postHtml = await postResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
        Assert.Contains("Enter a question prompt, fill in all four options", postHtml);
        Assert.Equal(originalStem, targetQuestion.Stem);
    }

    [Fact]
    public async Task PublishedQuizQuestionEdit_IsLockedOnGet_AndRejected409OnDirectPost()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var publishedQuestion = store.Quizzes.Single(q => q.QuizId == 1).Questions.First();
        var originalStem = publishedQuestion.Stem;
        var originalCorrectLabel = publishedQuestion.Choices.Single(c => c.IsCorrect).Label;

        var getResponse = await teacherClient.GetAsync($"/Teacher/Edit/1/Question/{publishedQuestion.QuestionId}");
        var getHtml = await getResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);
        Assert.Contains("Question editing is locked", getHtml);
        var mainStart = getHtml.IndexOf("<main", StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("<form", getHtml[mainStart..], StringComparison.OrdinalIgnoreCase);

        // Forge POST using a valid antiforgery token from a Draft page
        var draftQuestion = store.Quizzes.Single(q => q.QuizId == 2).Questions.Single();
        var draftHtml = await teacherClient.GetStringAsync($"/Teacher/Edit/2/Question/{draftQuestion.QuestionId}");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(draftHtml);

        using var forgedForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Stem"] = "Hacked stem on Published quiz",
            ["Input.OptionA"] = "1",
            ["Input.OptionB"] = "2",
            ["Input.OptionC"] = "3",
            ["Input.OptionD"] = "4",
            ["Input.CorrectLabel"] = "A"
        });

        var postResponse = await teacherClient.PostAsync($"/Teacher/Edit/1/Question/{publishedQuestion.QuestionId}", forgedForm);

        Assert.Equal(HttpStatusCode.Conflict, postResponse.StatusCode);
        Assert.Equal(originalStem, publishedQuestion.Stem);
        Assert.Equal(originalCorrectLabel, publishedQuestion.Choices.Single(c => c.IsCorrect).Label);
    }

    [Fact]
    public async Task ForeignTeacherAccessingAnotherTeachersDraftQuestion_ReturnsSanitized404()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacher1Client = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var foreignQuestion = store.Quizzes.Single(q => q.QuizId == 4).Questions.Single();

        var response = await teacher1Client.GetAsync($"/Teacher/Edit/4/Question/{foreignQuestion.QuestionId}");
        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task StudentDirectPostToEditQuestion_ReturnsHttp403()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var targetQuestion = store.Quizzes.Single(q => q.QuizId == 2).Questions.Single();

        var response = await studentClient.PostAsync(
            $"/Teacher/Edit/2/Question/{targetQuestion.QuestionId}",
            new FormUrlEncodedContent(new Dictionary<string, string>()));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }
}
