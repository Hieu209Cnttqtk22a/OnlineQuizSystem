using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Seed;

public sealed record SeedAccount(string Username, string FullName, UserRole Role);

public static class SeedAccounts
{
    public static readonly IReadOnlyList<SeedAccount> Default = new[]
    {
        new SeedAccount("teacher1", "Dr. Maya Chen", UserRole.Teacher),
        new SeedAccount("student1", "Alex Rivera", UserRole.Student),
        new SeedAccount("student2", "Jordan Lee", UserRole.Student)
    };
}
