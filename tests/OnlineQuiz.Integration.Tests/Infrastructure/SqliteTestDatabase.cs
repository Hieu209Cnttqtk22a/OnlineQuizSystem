using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Infrastructure.Persistence;

namespace OnlineQuiz.Integration.Tests.Infrastructure;

public sealed class SqliteTestDatabase : IDisposable
{
    private readonly string _directory;

    public SqliteTestDatabase()
    {
        _directory = Path.Combine(
            Path.GetTempPath(),
            "onlinequiz-tests",
            Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_directory);

        var databasePath = Path.Combine(_directory, "quiz-test.db");
        var builder = new SqliteConnectionStringBuilder
        {
            DataSource = databasePath,
            ForeignKeys = true,
            Pooling = false
        };

        ConnectionString = builder.ConnectionString;

        using var context = CreateContext();
        context.Database.Migrate();
    }

    public string ConnectionString { get; }

    public QuizDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<QuizDbContext>()
            .UseSqlite(ConnectionString)
            .Options;

        return new QuizDbContext(options);
    }

    public void Dispose()
    {
        SqliteConnection.ClearAllPools();

        if (Directory.Exists(_directory))
        {
            Directory.Delete(_directory, recursive: true);
        }
    }
}
