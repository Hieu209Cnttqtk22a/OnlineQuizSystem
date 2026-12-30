using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Features.Authentication.SignIn;
using OnlineQuizSystem.Web;
using OnlineQuizSystem.Web.Security;

namespace OnlineQuiz.Integration.Tests.Web;

public sealed class QuizWebApplicationFactory : WebApplicationFactory<Program>
{
    public const string DemoPassword = "Demo@123";

    private readonly string _directory;
    private readonly string _databasePath;

    public QuizWebApplicationFactory()
    {
        _directory = Path.Combine(Path.GetTempPath(), "onlinequiz-webtests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);
        _databasePath = Path.Combine(_directory, "web-test.db");
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configurationBuilder) =>
        {
            configurationBuilder.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] = $"Data Source={_databasePath}",
                ["Seed:Enabled"] = "true",
                ["Seed:DemoPassword"] = DemoPassword
            });
        });

        builder.ConfigureServices(services =>
        {
            services.AddSingleton<IStartupFilter, TestSignInEndpointStartupFilter>();
        });
    }

    public HttpClient CreateNoCookieClient()
        => CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = false
        });

    public HttpClient CreateCookieClient()
        => CreateClient(new WebApplicationFactoryClientOptions
        {
            AllowAutoRedirect = false,
            HandleCookies = true
        });

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        SqliteConnection.ClearAllPools();
        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }

    private sealed class TestSignInEndpointStartupFilter : IStartupFilter
    {
        public Action<IApplicationBuilder> Configure(Action<IApplicationBuilder> next)
        {
            return app =>
            {
                app.Use(async (context, nextMiddleware) =>
                {
                    if (context.Request.Path.Equals("/__test/signin", StringComparison.OrdinalIgnoreCase)
                        && HttpMethods.IsPost(context.Request.Method))
                    {
                        var form = await context.Request.ReadFormAsync(context.RequestAborted);
                        var useCase = context.RequestServices.GetRequiredService<ISignInUseCase>();
                        var cookieSignIn = context.RequestServices.GetRequiredService<ICookieSignInService>();

                        var result = await useCase.ExecuteAsync(
                            new SignInCommand(form["username"], form["password"]),
                            context.RequestAborted);

                        if (!result.Succeeded)
                        {
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            return;
                        }

                        await cookieSignIn.SignInAsync(context, result, context.RequestAborted);
                        context.Response.StatusCode = StatusCodes.Status204NoContent;
                        return;
                    }

                    if (context.Request.Path.Equals("/__test/me", StringComparison.OrdinalIgnoreCase)
                        && HttpMethods.IsGet(context.Request.Method))
                    {
                        var authentication = await context.AuthenticateAsync(QuizAuthDefaults.CookieScheme);
                        var principal = authentication.Principal;

                        if (principal?.Identity?.IsAuthenticated != true)
                        {
                            context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                            return;
                        }

                        var id = principal.FindFirst(ClaimTypes.NameIdentifier)?.Value;
                        var name = principal.FindFirst(ClaimTypes.Name)?.Value;
                        var role = principal.FindFirst(ClaimTypes.Role)?.Value;
                        var fullName = principal.FindFirst("full_name")?.Value;

                        context.Response.ContentType = "text/plain";
                        await context.Response.WriteAsync($"{id}|{name}|{role}|{fullName}");
                        return;
                    }

                    if (context.Request.Path.Equals("/__test/current-user", StringComparison.OrdinalIgnoreCase)
                        && HttpMethods.IsGet(context.Request.Method))
                    {
                        var authentication = await context.AuthenticateAsync(QuizAuthDefaults.CookieScheme);
                        if (authentication.Principal is not null)
                        {
                            context.User = authentication.Principal;
                        }

                        var currentUser = context.RequestServices.GetRequiredService<ICurrentUser>();
                        context.Response.ContentType = "text/plain";
                        await context.Response.WriteAsync(
                            $"{currentUser.IsAuthenticated}|{currentUser.UserId}|{currentUser.Username}|{currentUser.Role}");
                        return;
                    }

                    await nextMiddleware();
                });

                next(app);
            };
        }
    }
}
