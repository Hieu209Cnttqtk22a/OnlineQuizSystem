using System.Security.Claims;
using System.Text.Encodings.Web;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using OnlineQuizSystem.Web;

namespace OnlineQuiz.Web.Tests.Infrastructure;

public sealed class QuizWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string TestHeaderScheme = "TestHeaderAuth";
    public const string UserIdHeader = "X-Test-UserId";
    public const string UsernameHeader = "X-Test-Username";
    public const string FullNameHeader = "X-Test-FullName";
    public const string RoleHeader = "X-Test-Role";

    private readonly string _environmentName;
    private readonly bool _useTestHeaderAuth;
    private readonly Action<IServiceCollection>? _configureServices;

    public QuizWebApplicationFactory(
        string environmentName = "Development",
        bool useTestHeaderAuth = false,
        Action<IServiceCollection>? configureServices = null)
    {
        _environmentName = environmentName;
        _useTestHeaderAuth = useTestHeaderAuth;
        _configureServices = configureServices;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment(_environmentName);

        if (_useTestHeaderAuth)
        {
            builder.ConfigureServices(services =>
            {
                services.AddAuthentication(options =>
                {
                    options.DefaultAuthenticateScheme = TestHeaderScheme;
                    options.DefaultChallengeScheme = QuizAuthDefaults.CookieScheme;
                    options.DefaultForbidScheme = QuizAuthDefaults.CookieScheme;
                })
                .AddScheme<AuthenticationSchemeOptions, TestHeaderAuthHandler>(TestHeaderScheme, _ => { });
            });
        }

        if (_configureServices is not null)
        {
            builder.ConfigureServices(_configureServices);
        }
    }

    public HttpClient CreateNoRedirectClient()
        => CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    public HttpClient CreateRoleClient(int userId, string username, string fullName, string role)
    {
        var client = CreateNoRedirectClient();
        client.DefaultRequestHeaders.Add(UserIdHeader, userId.ToString());
        client.DefaultRequestHeaders.Add(UsernameHeader, username);
        client.DefaultRequestHeaders.Add(FullNameHeader, fullName);
        client.DefaultRequestHeaders.Add(RoleHeader, role);
        return client;
    }

    public async Task<HttpClient> CreateSignedInClientAsync(string username, string password)
    {
        var client = CreateNoRedirectClient();
        var getHtml = await client.GetStringAsync(QuizAuthDefaults.LoginPath);
        var token = ExtractAntiforgeryToken(getHtml);
        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["__RequestVerificationToken"] = token,
            ["Input.Username"] = username,
            ["Input.Password"] = password
        });

        var postResponse = await client.PostAsync(QuizAuthDefaults.LoginPath, form);
        if (postResponse.StatusCode != System.Net.HttpStatusCode.Redirect)
        {
            throw new InvalidOperationException($"Expected login redirect for '{username}', got {(int)postResponse.StatusCode}.");
        }

        return client;
    }

    public static string ExtractAntiforgeryToken(string html)
    {
        var match = Regex.Match(
            html,
            @"<input[^>]*name=""__RequestVerificationToken""[^>]*value=""([^""]+)""",
            RegexOptions.IgnoreCase);

        if (!match.Success)
        {
            match = Regex.Match(
                html,
                @"<input[^>]*value=""([^""]+)""[^>]*name=""__RequestVerificationToken""",
                RegexOptions.IgnoreCase);
        }

        if (!match.Success)
        {
            throw new InvalidOperationException("Antiforgery token input was not found in HTML response.");
        }

        return match.Groups[1].Value;
    }

    private sealed class TestHeaderAuthHandler : AuthenticationHandler<AuthenticationSchemeOptions>
    {
        public TestHeaderAuthHandler(
            IOptionsMonitor<AuthenticationSchemeOptions> options,
            ILoggerFactory logger,
            UrlEncoder encoder)
            : base(options, logger, encoder)
        {
        }

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(RoleHeader, out var roleValues)
                || string.IsNullOrWhiteSpace(roleValues))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            var userId = Request.Headers.TryGetValue(UserIdHeader, out var idValues) && !string.IsNullOrWhiteSpace(idValues)
                ? idValues.ToString()
                : "1";
            var username = Request.Headers.TryGetValue(UsernameHeader, out var userValues) && !string.IsNullOrWhiteSpace(userValues)
                ? userValues.ToString()
                : "testuser";
            var fullName = Request.Headers.TryGetValue(FullNameHeader, out var nameValues) && !string.IsNullOrWhiteSpace(nameValues)
                ? nameValues.ToString()
                : username;

            var claims = new[]
            {
                new Claim(ClaimTypes.NameIdentifier, userId),
                new Claim(ClaimTypes.Name, username),
                new Claim("full_name", fullName),
                new Claim(ClaimTypes.Role, roleValues.ToString())
            };

            var identity = new ClaimsIdentity(claims, TestHeaderScheme);
            var principal = new ClaimsPrincipal(identity);
            var ticket = new AuthenticationTicket(principal, TestHeaderScheme);
            return Task.FromResult(AuthenticateResult.Success(ticket));
        }
    }
}
