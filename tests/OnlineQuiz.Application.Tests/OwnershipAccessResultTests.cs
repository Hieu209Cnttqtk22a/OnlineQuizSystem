using OnlineQuiz.Application.Abstractions;
using Xunit;

namespace OnlineQuiz.Application.Tests;

public sealed class OwnershipAccessResultTests
{
    [Fact]
    public void Allowed_SetsAllowedStatusAndQuizId()
    {
        var result = OwnershipAccessResult.Allowed(42);

        Assert.True(result.IsAllowed);
        Assert.Equal(OwnershipAccessStatus.Allowed, result.Status);
        Assert.Equal(42, result.QuizId);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(-100)]
    public void Allowed_RejectsNonPositiveQuizId(int quizId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => OwnershipAccessResult.Allowed(quizId));
    }

    [Fact]
    public void Forbidden_SetsForbiddenStatusWithoutLeakingQuizId()
    {
        var result = OwnershipAccessResult.Forbidden();

        Assert.False(result.IsAllowed);
        Assert.Equal(OwnershipAccessStatus.Forbidden, result.Status);
        Assert.Null(result.QuizId);
    }

    [Fact]
    public void NotFound_SetsNotFoundStatusWithoutQuizId()
    {
        var result = OwnershipAccessResult.NotFound();

        Assert.False(result.IsAllowed);
        Assert.Equal(OwnershipAccessStatus.NotFound, result.Status);
        Assert.Null(result.QuizId);
    }
}
