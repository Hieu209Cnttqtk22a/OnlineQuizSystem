using System.Reflection;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Contracts.Student;
using OnlineQuiz.Domain.Entities;
using Xunit;

namespace OnlineQuiz.Application.Tests;

public sealed class StudentReadModelPrivacyTests
{
    private static readonly string[] ForbiddenTokens =
    [
        "correct",
        "key",
        "answer"
    ];

    private static readonly Type[] ForbiddenDomainTypes =
    [
        typeof(Quiz),
        typeof(Question),
        typeof(Choice),
        typeof(User),
        typeof(Attempt),
        typeof(Answer)
    ];

    [Fact]
    public void StudentResultReadModels_ExposeZeroAnswerKeyPasswordOrDomainEntities()
    {
        var resultDtoTypes = new[]
        {
            typeof(StudentAttemptResultDto),
            typeof(StudentAttemptHistoryItemDto)
        };

        var forbiddenResultTokens = new[] { "iscorrect", "key", "password", "hash", "answer" };

        var visited = new HashSet<Type>();
        var queue = new Queue<Type>(resultDtoTypes);

        foreach (var method in typeof(IStudentResultReadRepository).GetMethods())
        {
            EnqueueUnwrappedTypes(method.ReturnType, queue, visited);
        }

        while (queue.Count > 0)
        {
            var type = queue.Dequeue();

            Assert.DoesNotContain(type, ForbiddenDomainTypes);

            var members = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
                .Cast<MemberInfo>()
                .Concat(type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static));

            foreach (var member in members)
            {
                foreach (var forbidden in forbiddenResultTokens)
                {
                    Assert.DoesNotContain(forbidden, member.Name, StringComparison.OrdinalIgnoreCase);
                }

                var memberType = member switch
                {
                    PropertyInfo property => property.PropertyType,
                    FieldInfo field => field.FieldType,
                    _ => null
                };

                if (memberType is not null)
                {
                    EnqueueUnwrappedTypes(memberType, queue, visited);
                }
            }
        }
    }

    [Fact]
    public void StudentQuizReadModels_ExposeZeroAnswerKeyOrCorrectnessMembers_AndNoDomainEntities()
    {
        var dtoTypes = new[]
        {
            typeof(PublishedQuizSummaryDto),
            typeof(StudentQuizDetailDto),
            typeof(StudentQuestionDto),
            typeof(StudentChoiceDto)
        };

        var visited = new HashSet<Type>();
        var queue = new Queue<Type>(dtoTypes);

        foreach (var method in typeof(IStudentQuizReadRepository).GetMethods())
        {
            EnqueueUnwrappedTypes(method.ReturnType, queue, visited);
        }

        while (queue.Count > 0)
        {
            var type = queue.Dequeue();

            Assert.DoesNotContain(type, ForbiddenDomainTypes);

            var members = type.GetProperties(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static)
                .Cast<MemberInfo>()
                .Concat(type.GetFields(BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static));

            foreach (var member in members)
            {
                foreach (var forbidden in ForbiddenTokens)
                {
                    Assert.DoesNotContain(forbidden, member.Name, StringComparison.OrdinalIgnoreCase);
                }

                var memberType = member switch
                {
                    PropertyInfo property => property.PropertyType,
                    FieldInfo field => field.FieldType,
                    _ => null
                };

                if (memberType is not null)
                {
                    EnqueueUnwrappedTypes(memberType, queue, visited);
                }
            }
        }
    }

    private static void EnqueueUnwrappedTypes(Type type, Queue<Type> queue, HashSet<Type> visited)
    {
        if (type.IsGenericType)
        {
            foreach (var arg in type.GetGenericArguments())
            {
                EnqueueUnwrappedTypes(arg, queue, visited);
            }

            return;
        }

        if (type.IsArray && type.GetElementType() is { } elementType)
        {
            EnqueueUnwrappedTypes(elementType, queue, visited);
            return;
        }

        if (type.Namespace?.StartsWith("OnlineQuiz.", StringComparison.Ordinal) == true && visited.Add(type))
        {
            queue.Enqueue(type);
        }
    }
}
