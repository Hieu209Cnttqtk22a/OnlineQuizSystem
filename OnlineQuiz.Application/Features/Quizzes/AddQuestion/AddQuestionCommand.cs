using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Application.Features.Quizzes.AddQuestion;

public sealed record AddQuestionCommand(
    int TeacherId,
    int QuizId,
    string? Stem,
    string? ChoiceAText,
    string? ChoiceBText,
    string? ChoiceCText,
    string? ChoiceDText,
    ChoiceLabel? CorrectLabel);
