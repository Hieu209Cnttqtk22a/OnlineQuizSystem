using OnlineQuiz.Application.Features.Authentication.SignIn;
using Xunit;

namespace OnlineQuiz.Application.Tests;

public sealed class ApplicationArchitectureBoundaryTests
{
    [Fact]
    public void Application_DoesNotReferenceWebInfrastructureEfCoreSqliteOrAspNetCore()
    {
        var referencedAssemblyNames = typeof(SignInUseCase).Assembly
            .GetReferencedAssemblies()
            .Select(assembly => assembly.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain(referencedAssemblyNames, name =>
            name.StartsWith("OnlineQuiz.Infrastructure", StringComparison.Ordinal)
            || name.Equals("OnlineQuizSystem", StringComparison.Ordinal)
            || name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
            || name.StartsWith("Microsoft.Data.Sqlite", StringComparison.Ordinal)
            || name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }
}
