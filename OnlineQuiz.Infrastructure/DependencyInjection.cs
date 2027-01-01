using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Infrastructure.Persistence;
using OnlineQuiz.Infrastructure.Persistence.Repositories;
using OnlineQuiz.Infrastructure.Persistence.Seed;
using OnlineQuiz.Infrastructure.Security;

namespace OnlineQuiz.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, Func<IServiceProvider, string> connectionStringProvider)
    {
        ArgumentNullException.ThrowIfNull(connectionStringProvider);

        services.AddDbContext<QuizDbContext>((provider, options) =>
            options.UseSqlite(BuildConnectionString(connectionStringProvider(provider))));

        services.AddScoped<IUserRepository, EfUserRepository>();
        services.AddScoped<IQuizRepository, EfQuizRepository>();
        services.AddScoped<ITeacherQuizOwnershipGuard, EfTeacherQuizOwnershipGuard>();
        services.AddScoped<IQuestionChoiceRepository, EfQuestionChoiceRepository>();
        services.AddScoped<IQuizPublishPersistence, EfQuizPublishPersistence>();
        services.AddScoped<IStudentQuizReadRepository, EfStudentQuizReadRepository>();
        services.AddScoped<IAttemptPersistenceRepository, EfAttemptPersistenceRepository>();
        services.AddScoped<ISubmittedAttemptGradingSource, EfSubmittedAttemptGradingSource>();
        services.AddScoped<IGradingPersistenceRepository, EfGradingPersistenceRepository>();
        services.AddScoped<IStudentResultReadRepository, EfStudentResultReadRepository>();
        services.AddScoped<IDraftChoiceUpdateRepository, EfDraftChoiceUpdateRepository>();
        services.AddScoped<ITeacherResultsReadRepository, EfTeacherResultsReadRepository>();
        services.AddScoped<IdentityPasswordHasher>();
        services.AddScoped<IPasswordHasher>(provider => provider.GetRequiredService<IdentityPasswordHasher>());
        services.AddScoped<IPasswordVerifier>(provider => provider.GetRequiredService<IdentityPasswordHasher>());
        services.AddScoped<DatabaseSeeder>();

        return services;
    }

    private static string BuildConnectionString(string connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new ArgumentException("A SQLite connection string is required.", nameof(connectionString));
        }

        var builder = new SqliteConnectionStringBuilder(connectionString)
        {
            ForeignKeys = true
        };

        return builder.ConnectionString;
    }
}
