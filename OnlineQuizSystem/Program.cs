using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Infrastructure;
using OnlineQuiz.Infrastructure.Persistence;
using OnlineQuiz.Infrastructure.Persistence.Seed;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddRazorPages();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection")
    ?? "Data Source=onlinequiz.db";
builder.Services.AddInfrastructure(connectionString);

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<QuizDbContext>();
    dbContext.Database.Migrate();

    if (builder.Configuration.GetValue<bool>("Seed:Enabled"))
    {
        var demoPassword = builder.Configuration["Seed:DemoPassword"];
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

app.UseAuthorization();

app.MapStaticAssets();
app.MapRazorPages()
   .WithStaticAssets();

app.Run();

public partial class Program;
