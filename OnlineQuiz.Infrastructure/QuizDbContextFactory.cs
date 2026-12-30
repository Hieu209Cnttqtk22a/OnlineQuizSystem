using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using OnlineQuiz.Infrastructure.Persistence;

namespace OnlineQuiz.Infrastructure;

public sealed class QuizDbContextFactory : IDesignTimeDbContextFactory<QuizDbContext>
{
    public QuizDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<QuizDbContext>()
            .UseSqlite("Data Source=onlinequiz-design.db")
            .Options;

        return new QuizDbContext(options);
    }
}
