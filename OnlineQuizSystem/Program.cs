using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineQuiz.Application.Features.Authentication.SignIn;
using OnlineQuiz.Application.Features.Quizzes.AddQuestion;
using OnlineQuiz.Application.Features.Quizzes.CreateDraft;
using OnlineQuiz.Application.Features.Quizzes.Publish;
using OnlineQuiz.Infrastructure;
using OnlineQuiz.Infrastructure.Persistence;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Services.InMemory;
using OnlineQuizSystem.Web;
using OnlineQuizSystem.Web.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.TryAddSingleton<IAuthUiGateway, InMemoryAuthUiGateway>();
builder.Services.TryAddSingleton<InMemoryQuizUiStore>();
builder.Services.TryAddSingleton<ITeacherQuizUiService>(sp => sp.GetRequiredService<InMemoryQuizUiStore>());

builder.Services.AddScoped<ISignInUseCase, SignInUseCase>();
builder.Services.AddScoped<ICreateDraftQuizUseCase, CreateDraftQuizUseCase>();
builder.Services.AddScoped<IAddQuestionUseCase, AddQuestionUseCase>();
builder.Services.AddScoped<IPublishQuizUseCase, PublishQuizUseCase>();
builder.Services.AddScoped<ICookieSignInService, CookieSignInService>();

builder.Services
    .AddAuthentication(QuizAuthDefaults.CookieScheme)
    .AddCookie(QuizAuthDefaults.CookieScheme, options =>
    {
        options.LoginPath = QuizAuthDefaults.LoginPath;
        options.LogoutPath = QuizAuthDefaults.LogoutPath;
        options.AccessDeniedPath = QuizAuthDefaults.AccessDeniedPath;
        options.ExpireTimeSpan = QuizAuthDefaults.CookieLifetime;
        options.SlidingExpiration = true;
        options.Cookie.Name = QuizAuthDefaults.CookieName;
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
        options.Events = new CookieAuthenticationEvents
        {
            OnRedirectToAccessDenied = context =>
            {
                if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method))
                {
                    context.Response.StatusCode = StatusCodes.Status403Forbidden;
                    return Task.CompletedTask;
                }

                context.Response.Redirect(context.RedirectUri);
                return Task.CompletedTask;
            }
        };
    });

builder.Services.AddAuthorization(options =>
{
    options.AddPolicy(QuizRoles.TeacherOnlyPolicy, policy =>
        policy.RequireAuthenticatedUser().RequireRole(QuizRoles.Teacher));
    options.AddPolicy(QuizRoles.StudentOnlyPolicy, policy =>
        policy.RequireAuthenticatedUser().RequireRole(QuizRoles.Student));
});

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Teacher", QuizRoles.TeacherOnlyPolicy);
    options.Conventions.AuthorizeFolder("/Student", QuizRoles.StudentOnlyPolicy);
});

builder.Services.AddInfrastructure(provider =>
    provider.GetRequiredService<IConfiguration>().GetConnectionString("DefaultConnection")
    ?? "Data Source=onlinequiz.db");

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<QuizDbContext>();
    dbContext.Database.Migrate();

    if (app.Configuration.GetValue<bool>("Seed:Enabled"))
    {
        var demoPassword = app.Configuration["Seed:DemoPassword"];
        if (!string.IsNullOrWhiteSpace(demoPassword))
        {
            await scope.ServiceProvider.GetRequiredService<DatabaseSeeder>().SeedUsersAsync(demoPassword);
        }
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseHttpsRedirection();

app.Use(async (context, next) =>
{
    await next();

    if (context.Response.StatusCode == StatusCodes.Status404NotFound
        && !context.Response.HasStarted
        && HttpMethods.IsGet(context.Request.Method)
        && !context.Request.Path.StartsWithSegments("/NotFound", StringComparison.OrdinalIgnoreCase))
    {
        context.SetEndpoint(null);
        context.Request.RouteValues.Clear();
        context.Request.Path = "/NotFound";
        context.Request.QueryString = QueryString.Empty;
        await next();
    }
});

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();

public partial class Program;
