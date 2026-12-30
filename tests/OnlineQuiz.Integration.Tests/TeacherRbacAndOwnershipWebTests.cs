using System.Net;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Domain.Entities;
using OnlineQuiz.Domain.Enums;
using OnlineQuiz.Infrastructure.Persistence;
using OnlineQuiz.Integration.Tests.Web;
using OnlineQuizSystem.Services.InMemory;
using Xunit;

namespace OnlineQuiz.Integration.Tests;

public sealed class TeacherRbacAndOwnershipWebTests
{
    private static async Task<HttpClient> CreateSignedInClientAsync(QuizWebApplicationFactory factory, string username)
    {
        var client = factory.CreateCookieClient();
        var response = await client.PostAsync("/__test/signin", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["username"] = username,
            ["password"] = QuizWebApplicationFactory.DemoPassword
        }));

        Assert.Equal(HttpStatusCode.NoContent, response.StatusCode);
        return client;
    }

    [Fact]
    public async Task Web03_Tc0405_StudentDirectPostToTeacherQuizzesCreate_Returns403AndZeroDbWrites()
    {
        using var factory = new QuizWebApplicationFactory();
        using var studentClient = await CreateSignedInClientAsync(factory, "student1");

        int initialDbQuizCount;
        int initialUiStoreCount;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuizDbContext>();
            initialDbQuizCount = await db.Quizzes.CountAsync();
            initialUiStoreCount = scope.ServiceProvider.GetRequiredService<InMemoryQuizUiStore>().Quizzes.Count;
        }

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Title"] = "Forged Student Draft Quiz"
        });

        var response = await studentClient.PostAsync("/Teacher/Quizzes/Create", form);

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);

        using var verificationScope = factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<QuizDbContext>();
        Assert.Equal(initialDbQuizCount, await verificationDb.Quizzes.CountAsync());
        Assert.Equal(
            initialUiStoreCount,
            verificationScope.ServiceProvider.GetRequiredService<InMemoryQuizUiStore>().Quizzes.Count);
    }

    [Fact]
    public async Task Web05_PostWithoutAntiforgeryToken_IsRejectedWithZeroWrites()
    {
        using var factory = new QuizWebApplicationFactory();
        using var teacherClient = await CreateSignedInClientAsync(factory, "teacher1");

        int initialDbQuizCount;
        int initialUiStoreCount;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuizDbContext>();
            initialDbQuizCount = await db.Quizzes.CountAsync();
            initialUiStoreCount = scope.ServiceProvider.GetRequiredService<InMemoryQuizUiStore>().Quizzes.Count;
        }

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Title"] = "Missing Antiforgery Quiz"
        });

        var response = await teacherClient.PostAsync("/Teacher/Quizzes/Create", form);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);

        using var verificationScope = factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<QuizDbContext>();
        Assert.Equal(initialDbQuizCount, await verificationDb.Quizzes.CountAsync());
        Assert.Equal(
            initialUiStoreCount,
            verificationScope.ServiceProvider.GetRequiredService<InMemoryQuizUiStore>().Quizzes.Count);
    }

    [Fact]
    public async Task Web04_AnonymousPostToTeacherQuizzesCreate_IsChallengedWithZeroWrites()
    {
        using var factory = new QuizWebApplicationFactory();
        using var anonymousClient = factory.CreateNoCookieClient();

        int initialUiStoreCount;
        using (var scope = factory.Services.CreateScope())
        {
            initialUiStoreCount = scope.ServiceProvider.GetRequiredService<InMemoryQuizUiStore>().Quizzes.Count;
        }

        using var form = new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["Input.Title"] = "Anonymous Quiz Attempt"
        });

        var response = await anonymousClient.PostAsync("/Teacher/Quizzes/Create", form);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/Account/Login", response.Headers.Location?.PathAndQuery ?? response.Headers.Location?.OriginalString ?? string.Empty);

        using var verificationScope = factory.Services.CreateScope();
        var verificationDb = verificationScope.ServiceProvider.GetRequiredService<QuizDbContext>();
        Assert.Equal(0, await verificationDb.Quizzes.CountAsync());
        Assert.Equal(
            initialUiStoreCount,
            verificationScope.ServiceProvider.GetRequiredService<InMemoryQuizUiStore>().Quizzes.Count);
    }

    [Fact]
    public async Task Web06_TeacherA_CannotAccessTeacherBQuiz_ViaAuthenticatedPrincipalAndOwnershipGuard()
    {
        const string teacher2SecretTitle = "Teacher 2 Secret Draft";

        using var factory = new QuizWebApplicationFactory();

        int teacherAId;
        int teacherBId;
        int quizAId;
        int quizBId;
        using (var scope = factory.Services.CreateScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<QuizDbContext>();
            var hasher = scope.ServiceProvider.GetRequiredService<IPasswordHasher>();

            var teacherA = await db.Users.SingleAsync(user => user.Username == "teacher1");
            var teacherB = new User("teacher2", "Prof. Owen Grant", UserRole.Teacher, hasher.HashPassword("teacher2", QuizWebApplicationFactory.DemoPassword));
            db.Users.Add(teacherB);
            await db.SaveChangesAsync();

            var quizA = Quiz.CreateDraft(teacherA.UserId, "Teacher 1 Owned Draft");
            var quizB = Quiz.CreateDraft(teacherB.UserId, teacher2SecretTitle);
            db.Quizzes.AddRange(quizA, quizB);
            await db.SaveChangesAsync();

            teacherAId = teacherA.UserId;
            teacherBId = teacherB.UserId;
            quizAId = quizA.QuizId;
            quizBId = quizB.QuizId;
        }

        using var teacherAClient = await CreateSignedInClientAsync(factory, "teacher1");

        var meResponse = await teacherAClient.GetAsync("/__test/me");
        Assert.Equal(HttpStatusCode.OK, meResponse.StatusCode);
        var identityParts = (await meResponse.Content.ReadAsStringAsync()).Split('|');
        var authenticatedTeacherId = int.Parse(identityParts[0]);
        Assert.Equal(teacherAId, authenticatedTeacherId);

        var listResponse = await teacherAClient.GetAsync("/Teacher/Quizzes");
        Assert.Equal(HttpStatusCode.OK, listResponse.StatusCode);
        var listHtml = await listResponse.Content.ReadAsStringAsync();
        Assert.DoesNotContain(teacher2SecretTitle, listHtml);
        Assert.DoesNotContain("Teacher Two Private Draft", listHtml);

        using var guardScope = factory.Services.CreateScope();
        var guard = guardScope.ServiceProvider.GetRequiredService<ITeacherQuizOwnershipGuard>();

        var ownResult = await guard.EnsureOwnsQuizAsync(authenticatedTeacherId, quizAId);
        Assert.Equal(OwnershipAccessStatus.Allowed, ownResult.Status);
        Assert.NotNull(await guard.FindOwnedQuizAsync(authenticatedTeacherId, quizAId));

        var crossTeacherResult = await guard.EnsureOwnsQuizAsync(authenticatedTeacherId, quizBId);
        Assert.Equal(OwnershipAccessStatus.Forbidden, crossTeacherResult.Status);
        Assert.Null(crossTeacherResult.QuizId);
        Assert.Null(await guard.FindOwnedQuizAsync(authenticatedTeacherId, quizBId));

        var teacherBOwnResult = await guard.EnsureOwnsQuizAsync(teacherBId, quizBId);
        Assert.Equal(OwnershipAccessStatus.Allowed, teacherBOwnResult.Status);
    }
}
