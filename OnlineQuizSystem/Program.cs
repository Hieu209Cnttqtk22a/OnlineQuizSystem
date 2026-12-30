using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Features.Authentication.SignIn;
using OnlineQuiz.Application.Features.Quizzes.CreateDraft;
using OnlineQuiz.Infrastructure;
using OnlineQuiz.Infrastructure.Persistence;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuizSystem.Web;
using OnlineQuizSystem.Web.Security;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Teacher", QuizRoles.TeacherOnlyPolicy);
    options.Conventions.AuthorizeFolder("/Student", QuizRoles.StudentOnlyPolicy);
});
builder.Services.AddScoped<ISignInUseCase, SignInUseCase>();
builder.Services.AddScoped<ICookieSignInService, CookieSignInService>();
builder.Services.AddScoped<ICreateDraftQuizUseCase, CreateDraftQuizUseCase>();
builder.Services.AddHttpContextAccessor();
builder.Services.AddScoped<ICurrentUser, HttpContextCurrentUser>();

builder.Services.AddAuthentication(QuizAuthDefaults.CookieScheme)
    .AddCookie(QuizAuthDefaults.CookieScheme, options =>
    {
        options.LoginPath = QuizAuthDefaults.LoginPath;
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

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();

public partial class Program;
