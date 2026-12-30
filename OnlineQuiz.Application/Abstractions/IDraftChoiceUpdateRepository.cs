using OnlineQuiz.Application.Contracts.Teacher;

namespace OnlineQuiz.Application.Abstractions;

public interface IDraftChoiceUpdateRepository
{
    Task<DraftChoiceUpdateResult> UpdateDraftQuestionChoicesAndKeyAsync(
        int teacherId,
        DraftQuestionUpdateRequest request,
        CancellationToken cancellationToken = default);
}
