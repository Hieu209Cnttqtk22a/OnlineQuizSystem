using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.Extensions.DependencyInjection.Extensions;
using OnlineQuizSystem.Services.Abstractions;
using OnlineQuizSystem.Services.InMemory;
using OnlineQuizSystem.Web;

var builder = WebApplication.CreateBuilder(args);

builder.Services.TryAddSingleton<IAuthUiGateway, InMemoryAuthUiGateway>();
builder.Services.TryAddSingleton<InMemoryQuizUiStore>();
builder.Services.TryAddSingleton<ITeacherQuizUiService>(sp => sp.GetRequiredService<InMemoryQuizUiStore>());
builder.Services.TryAddSingleton<IStudentQuizUiService>(sp => sp.GetRequiredService<InMemoryQuizUiStore>());

builder.Services
    .AddAuthentication(QuizAuthDefaults.CookieScheme)
    .AddCookie(QuizAuthDefaults.CookieScheme, options =>
    {
        options.LoginPath = QuizAuthDefaults.LoginPath;
        options.LogoutPath = QuizAuthDefaults.LogoutPath;
        options.AccessDeniedPath = QuizAuthDefaults.AccessDeniedPath;
        options.ExpireTimeSpan = QuizAuthDefaults.CookieLifetime;
        options.SlidingExpiration = true;
        options.Cookie.Name = "OnlineQuiz.Auth";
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

var app = builder.Build();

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
