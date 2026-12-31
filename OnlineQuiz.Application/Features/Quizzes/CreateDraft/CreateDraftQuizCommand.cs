namespace OnlineQuiz.Application.Features.Quizzes.CreateDraft;

public sealed record CreateDraftQuizCommand(int TeacherId, string? Title);
