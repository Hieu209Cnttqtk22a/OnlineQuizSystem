using System.Net;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S1T09TeacherQuizListAndCreateDraftTests
{
    [Fact]
    public async Task TeacherQuizList_ShowsOnlyOwnedQuizzes_AndHidesOtherTeachersQuizzes()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacher1Client = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await teacher1Client.GetAsync("/Teacher/Quizzes");
        var html = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("Week 1 Math Quiz", html);
        Assert.Contains("Cell Biology Fundamentals", html);
        Assert.DoesNotContain("Teacher Two Private Draft", html);
        Assert.DoesNotContain("World History Essentials", html);
    }

    [Fact]
    public async Task TeacherCreateDraft_NormalTitle_PersistsDraftAndShowsAfterReload()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var createHtml = await teacherClient.GetStringAsync("/Teacher/Quizzes/Create");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(createHtml);

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Title"] = "  Algebra Checkpoint 1  "
        });

        var postResponse = await teacherClient.PostAsync("/Teacher/Quizzes/Create", form);
        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);
        Assert.StartsWith("/Teacher/Edit/", postResponse.Headers.Location?.ToString(), StringComparison.OrdinalIgnoreCase);

        var reloadedHtml = await teacherClient.GetStringAsync("/Teacher/Quizzes");
        Assert.Contains("Algebra Checkpoint 1", reloadedHtml);
        Assert.Contains("Draft", reloadedHtml);
    }

    [Fact]
    public async Task TeacherCreateDraft_SingleCharTitleQ_IsAcceptedAndPersisted()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher2", InMemoryAuthUiGateway.DefaultDemoPassword);

        var createHtml = await teacherClient.GetStringAsync("/Teacher/Quizzes/Create");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(createHtml);

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Title"] = "Q"
        });

        var postResponse = await teacherClient.PostAsync("/Teacher/Quizzes/Create", form);
        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);

        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        Assert.Contains(store.Quizzes, q => q.TeacherId == 2 && q.Title == "Q" && q.Status == "Draft");
    }

    [Theory]
    [InlineData("")]
    [InlineData("     ")]
    public async Task TeacherCreateDraft_EmptyOrWhitespaceTitle_IsRejectedWithZeroWrites(string invalidTitle)
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var initialCount = store.Quizzes.Count;

        var createHtml = await teacherClient.GetStringAsync("/Teacher/Quizzes/Create");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(createHtml);

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Title"] = invalidTitle
        });

        var postResponse = await teacherClient.PostAsync("/Teacher/Quizzes/Create", form);
        var html = await postResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
        Assert.Contains("Enter a quiz title.", html);
        Assert.Equal(initialCount, store.Quizzes.Count);
    }

    [Fact]
    public async Task StudentDirectPostToTeacherCreate_ReturnsHttp403_AndZeroWrites()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var initialCount = store.Quizzes.Count;

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Title"] = "Forged Student Quiz"
        });

        var postResponse = await studentClient.PostAsync("/Teacher/Quizzes/Create", form);

        Assert.Equal(HttpStatusCode.Forbidden, postResponse.StatusCode);
        Assert.Equal(initialCount, store.Quizzes.Count);
        Assert.DoesNotContain(store.Quizzes, q => q.Title == "Forged Student Quiz");
    }

    [Fact]
    public async Task StudentGetTeacherQuizzes_RedirectsToAccessDenied_WhichReturns403()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await factory.CreateSignedInClientAsync("student1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var response = await studentClient.GetAsync("/Teacher/Quizzes");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/AccessDenied", response.Headers.Location?.AbsolutePath);

        var deniedResponse = await studentClient.GetAsync(response.Headers.Location);
        Assert.Equal(HttpStatusCode.Forbidden, deniedResponse.StatusCode);
    }

    [Fact]
    public async Task AnonymousAccessToTeacherQuizzes_ChallengesToLogin()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateNoRedirectClient();

        var response = await client.GetAsync("/Teacher/Quizzes");

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.Equal("/Account/Login", response.Headers.Location?.AbsolutePath);
    }

    [Fact]
    public async Task TeacherCreatePost_WithoutAntiforgeryToken_IsRejectedWithZeroWrites()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);
        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var initialCount = store.Quizzes.Count;

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Title"] = "No CSRF Quiz"
        });

        var postResponse = await teacherClient.PostAsync("/Teacher/Quizzes/Create", form);

        Assert.Equal(HttpStatusCode.BadRequest, postResponse.StatusCode);
        Assert.Equal(initialCount, store.Quizzes.Count);
    }

    [Fact]
    public async Task TeacherCreatePost_IgnoresForgedTeacherId_AndAssignsAuthenticatedTeacher()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacher1Client = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var createHtml = await teacher1Client.GetStringAsync("/Teacher/Quizzes/Create");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(createHtml);

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Title"] = "Owner Guarded Quiz",
            ["Input.TeacherId"] = "2",
            ["TeacherId"] = "2",
            ["Status"] = "Published"
        });

        var postResponse = await teacher1Client.PostAsync("/Teacher/Quizzes/Create", form);
        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);

        var store = factory.Services.GetRequiredService<InMemoryQuizUiStore>();
        var created = Assert.Single(store.Quizzes, q => q.Title == "Owner Guarded Quiz");
        Assert.Equal(1, created.TeacherId);
        Assert.Equal("Draft", created.Status);
    }

    [Fact]
    public async Task TeacherQuizList_StatusFilterAndSearch_WorkViaServerGet()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacher1Client = await factory.CreateSignedInClientAsync("teacher1", InMemoryAuthUiGateway.DefaultDemoPassword);

        var draftHtml = await teacher1Client.GetStringAsync("/Teacher/Quizzes?status=Draft");
        Assert.Contains("Cell Biology Fundamentals", draftHtml);
        Assert.DoesNotContain("Week 1 Math Quiz", draftHtml);

        var searchHtml = await teacher1Client.GetStringAsync("/Teacher/Quizzes?q=Math");
        Assert.Contains("Week 1 Math Quiz", searchHtml);
        Assert.DoesNotContain("Cell Biology Fundamentals", searchHtml);
    }
}
