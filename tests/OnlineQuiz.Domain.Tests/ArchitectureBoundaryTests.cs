using OnlineQuiz.Domain.Entities;
using Xunit;

namespace OnlineQuiz.Domain.Tests;

public sealed class ArchitectureBoundaryTests
{
    [Fact]
    public void Domain_DoesNotReferenceInfrastructureWebEfCoreOrAspNetCore()
    {
        var referencedAssemblyNames = typeof(User).Assembly
            .GetReferencedAssemblies()
            .Select(assembly => assembly.Name ?? string.Empty)
            .ToArray();

        Assert.DoesNotContain(referencedAssemblyNames, name =>
            name.StartsWith("OnlineQuiz.Infrastructure", StringComparison.Ordinal)
            || name.StartsWith("OnlineQuiz.Application", StringComparison.Ordinal)
            || name.Equals("OnlineQuizSystem", StringComparison.Ordinal)
            || name.StartsWith("Microsoft.EntityFrameworkCore", StringComparison.Ordinal)
            || name.StartsWith("Microsoft.AspNetCore", StringComparison.Ordinal));
    }
}
