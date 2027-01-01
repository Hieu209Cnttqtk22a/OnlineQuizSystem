using Microsoft.EntityFrameworkCore;
using OnlineQuiz.Application.Abstractions;
using OnlineQuiz.Application.Contracts.Grading;
using OnlineQuiz.Domain.Enums;

namespace OnlineQuiz.Infrastructure.Persistence.Repositories;

public sealed class EfSubmittedAttemptGradingSource : ISubmittedAttemptGradingSource
{
    private readonly QuizDbContext _dbContext;

    public EfSubmittedAttemptGradingSource(QuizDbContext dbContext)
    {
        _dbContext = dbContext ?? throw new ArgumentNullException(nameof(dbContext));
    }

    public async Task<SubmittedAttemptGradingPayload?> GetSubmittedAttemptForGradingAsync(
        int attemptId,
        CancellationToken cancellationToken = default)
    {
        if (attemptId <= 0)
        {
            return null;
        }

        var attempt = await _dbContext.Attempts
            .AsNoTracking()
            .Where(a => a.AttemptId == attemptId
                && a.Status == AttemptStatus.Submitted
                && a.SubmittedAtUtc != null
                && a.Quiz != null
                && a.Quiz.Status == QuizStatus.Published)
            .Select(a => new
            {
                a.AttemptId,
                a.QuizId,
                a.StudentId,
                SubmittedAtUtc = a.SubmittedAtUtc!.Value,
                TotalQuizQuestionCount = a.Quiz!.Questions.Count,
                Answers = a.Answers
                    .OrderBy(ans => ans.QuestionId)
                    .Select(ans => new SubmittedAnswerSelection(ans.QuestionId, ans.ChoiceId))
                    .ToList()
            })
            .SingleOrDefaultAsync(cancellationToken);

        if (attempt is null || attempt.TotalQuizQuestionCount < 1)
        {
            return null;
        }

        return new SubmittedAttemptGradingPayload(
            attempt.AttemptId,
            attempt.QuizId,
            attempt.StudentId,
            attempt.TotalQuizQuestionCount,
            attempt.SubmittedAtUtc,
            attempt.Answers);
    }
}
