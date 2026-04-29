using Application.Commands.Feedback;

namespace Application.Interfaces;

public interface IGoogleSheetService
{
    Task<bool> SendFeedbackAsync(SubmitFeedbackCommand payload, CancellationToken cancellationToken = default);
}
