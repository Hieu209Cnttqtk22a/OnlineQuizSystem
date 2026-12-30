using System.Net;
using OnlineQuiz.Web.Tests.Infrastructure;
using OnlineQuizSystem.Services.InMemory;
using OnlineQuizSystem.Web;
using Xunit;

namespace OnlineQuiz.Web.Tests;

public sealed class S1T02LoginAndRoleRedirectTests
{
    [Fact]
    public async Task TeacherLogin_WithValidCredentials_IssuesHttpOnlyCookie_AndRedirectsToTeacherQuizzes()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateNoRedirectClient();

        var getResponse = await client.GetAsync("/Account/Login");
        var getHtml = await getResponse.Content.ReadAsStringAsync();
        Assert.Equal(HttpStatusCode.OK, getResponse.StatusCode);

        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(getHtml);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Username"] = "teacher1",
            ["Input.Password"] = InMemoryAuthUiGateway.DefaultDemoPassword
        });

        var postResponse = await client.PostAsync("/Account/Login", form);

        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);
        Assert.Equal("/Teacher/Quizzes", postResponse.Headers.Location?.ToString());
        Assert.True(postResponse.Headers.TryGetValues("Set-Cookie", out var cookies));
        Assert.Contains(cookies!, c => c.Contains("OnlineQuiz.Auth=", StringComparison.Ordinal) && c.Contains("httponly", StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task StudentLogin_WithValidCredentials_IssuesHttpOnlyCookie_AndRedirectsToStudentQuizzes()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateNoRedirectClient();

        var getHtml = await client.GetStringAsync("/Account/Login");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(getHtml);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Username"] = "student1",
            ["Input.Password"] = InMemoryAuthUiGateway.DefaultDemoPassword
        });

        var postResponse = await client.PostAsync("/Account/Login", form);

        Assert.Equal(HttpStatusCode.Redirect, postResponse.StatusCode);
        Assert.Equal("/Student/Quizzes", postResponse.Headers.Location?.ToString());
    }

    [Theory]
    [InlineData("teacher1", "WrongPassword!")]
    [InlineData("nonexistent_user", "UnknownSecret#999")]
    public async Task InvalidCredentials_ReturnsGenericError_AndIssuesNoAuthCookie(string username, string password)
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateNoRedirectClient();

        var getHtml = await client.GetStringAsync("/Account/Login");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(getHtml);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Username"] = username,
            ["Input.Password"] = password
        });

        var postResponse = await client.PostAsync("/Account/Login", form);
        var postHtml = await postResponse.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, postResponse.StatusCode);
        Assert.Contains("The username or password is incorrect.", postHtml);
        Assert.DoesNotContain(password, postHtml);
        if (postResponse.Headers.TryGetValues("Set-Cookie", out var cookies))
        {
            Assert.DoesNotContain(cookies, c => c.Contains("OnlineQuiz.Auth=", StringComparison.Ordinal));
        }
    }

    [Fact]
    public async Task LoginPost_WithoutAntiforgeryToken_IsRejectedWithBadRequest()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateNoRedirectClient();

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Username"] = "teacher1",
            ["Input.Password"] = InMemoryAuthUiGateway.DefaultDemoPassword
        });

        var postResponse = await client.PostAsync("/Account/Login", form);

        Assert.Equal(HttpStatusCode.BadRequest, postResponse.StatusCode);
    }

    [Fact]
    public async Task Login_RejectsExternalOpenRedirect_AndCrossRoleReturnUrl()
    {
        using var factory = new QuizWebApplicationFactory();
        using var client = factory.CreateNoRedirectClient();

        var getHtml = await client.GetStringAsync("/Account/Login");
        var token = QuizWebApplicationFactory.ExtractAntiforgeryToken(getHtml);

        using var externalForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Username"] = "student1",
            ["Input.Password"] = InMemoryAuthUiGateway.DefaultDemoPassword,
            ["Input.ReturnUrl"] = "https://evil.example.com/phish"
        });

        var externalResp = await client.PostAsync("/Account/Login", externalForm);
        Assert.Equal(HttpStatusCode.Redirect, externalResp.StatusCode);
        Assert.Equal("/Student/Quizzes", externalResp.Headers.Location?.ToString());

        using var crossRoleClient = factory.CreateNoRedirectClient();
        var getHtml2 = await crossRoleClient.GetStringAsync("/Account/Login?ReturnUrl=%2FTeacher%2FQuizzes");
        var token2 = QuizWebApplicationFactory.ExtractAntiforgeryToken(getHtml2);
        using var crossRoleForm = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token2,
            ["Input.Username"] = "student1",
            ["Input.Password"] = InMemoryAuthUiGateway.DefaultDemoPassword,
            ["Input.ReturnUrl"] = "/Teacher/Quizzes"
        });

        var crossRoleResp = await crossRoleClient.PostAsync("/Account/Login", crossRoleForm);
        Assert.Equal(HttpStatusCode.Redirect, crossRoleResp.StatusCode);
        Assert.Equal("/Student/Quizzes", crossRoleResp.Headers.Location?.ToString());
    }

    [Fact]
    public async Task AlreadySignedInUser_VisitingLogin_RedirectsToRoleWorkspace()
    {
        using var factory = new QuizWebApplicationFactory(useTestHeaderAuth: true);
        using var teacherClient = factory.CreateRoleClient(1, "teacher1", "Dr. Maya Chen", QuizRoles.Teacher);
        using var studentClient = factory.CreateRoleClient(3, "student1", "Alex Rivera", QuizRoles.Student);

        var teacherResp = await teacherClient.GetAsync("/Account/Login");
        var studentResp = await studentClient.GetAsync("/Account/Login");

        Assert.Equal(HttpStatusCode.Redirect, teacherResp.StatusCode);
        Assert.Equal("/Teacher/Quizzes", teacherResp.Headers.Location?.ToString());
        Assert.Equal(HttpStatusCode.Redirect, studentResp.StatusCode);
        Assert.Equal("/Student/Quizzes", studentResp.Headers.Location?.ToString());
    }

    [Fact]
    public async Task LoginPage_ShowsDemoAccountsInDevelopment_AndHidesThemInProduction()
    {
        using var devFactory = new QuizWebApplicationFactory(environmentName: "Development");
        using var devClient = devFactory.CreateNoRedirectClient();
        var devHtml = await devClient.GetStringAsync("/Account/Login");
        Assert.Contains("data-dev-demo-accounts=\"true\"", devHtml);
        Assert.Contains("teacher1", devHtml);

        using var prodFactory = new QuizWebApplicationFactory(environmentName: "Production");
        using var prodClient = prodFactory.CreateNoRedirectClient();
        var prodHtml = await prodClient.GetStringAsync("/Account/Login");
        Assert.DoesNotContain("data-dev-demo-accounts", prodHtml);
        Assert.DoesNotContain(InMemoryAuthUiGateway.DefaultDemoPassword, prodHtml);
    }
}
