using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Application.Contracts.Student;

public sealed record PublishedQuizSummaryDto(
    int QuizId,
    string Title,
    int QuestionCount,
    DateTime? PublishedAtUtc);

public sealed record StudentChoiceDto(
    int ChoiceId,
    ChoiceLabel Label,
    string ChoiceText);

public sealed record StudentQuestionDto(
    int QuestionId,
    int QuestionNo,
    string Stem,
    IReadOnlyList<StudentChoiceDto> Choices);

public sealed record StudentQuizDetailDto(
    int QuizId,
    string Title,
    DateTime? PublishedAtUtc,
    IReadOnlyList<StudentQuestionDto> Questions);
