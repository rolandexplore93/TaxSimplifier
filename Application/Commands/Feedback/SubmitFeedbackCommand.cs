using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Feedback;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.Feedback)]
public class SubmitFeedbackCommand : IRequest<bool>
{
    [Required]
    public string UserId { get; set; } = string.Empty;

    public string? Email { get; set; }

    [Required]
    public string Message { get; set; } = string.Empty;

    public string? Problem { get; set; }

    [Required]
    public string PageUrl { get; set; } = string.Empty;

    [JsonIgnore]
    public string Status { get; set; } = "New";

    [JsonIgnore]
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}

public class SubmitFeedbackCommandValidator : AbstractValidator<SubmitFeedbackCommand>
{
    public SubmitFeedbackCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required")
            .MaximumLength(200).WithMessage("User ID cannot exceed 200 characters");

        RuleFor(x => x.Email)
            .EmailAddress().WithMessage("Email address is not valid")
            .MaximumLength(200).WithMessage("Email cannot exceed 200 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Email));

        RuleFor(x => x.Message)
            .NotEmpty().WithMessage("Message is required")
            .MaximumLength(2000).WithMessage("Message cannot exceed 2000 characters");

        RuleFor(x => x.Problem)
            .MaximumLength(500).WithMessage("Problem description cannot exceed 500 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.Problem));

        RuleFor(x => x.PageUrl)
            .NotEmpty().WithMessage("Page URL is required")
            .MaximumLength(500).WithMessage("Page URL cannot exceed 500 characters");
    }
}

public class SubmitFeedbackCommandHandler : IRequestHandler<SubmitFeedbackCommand, bool>
{
    private readonly IGoogleSheetService _googleSheetService;
    private readonly ILoggerManager _logger;

    public SubmitFeedbackCommandHandler(IGoogleSheetService googleSheetService, ILoggerManager logger)
    {
        _googleSheetService = googleSheetService;
        _logger = logger;
    }

    public async Task<bool> Handle(SubmitFeedbackCommand request, CancellationToken cancellationToken)
    {
        var success = await _googleSheetService.SendFeedbackAsync(request, cancellationToken);
        if (!success)
        {
            return false;
            //throw new DomainException(
            //    userMessage: "We could not submit your feedback at this time. Please try again later.",
            //    logMessage: $"GoogleSheetService returned failure for UserId: {request.UserId}",
            //    errorCode: ErrorCodes.ExternalServiceError,
            //    statusCode: StatusCodes.InternalServerError);
        }
        _logger.LogInfo("UserId {UserId}: Feedback submitted successfully", request.UserId);
        return true;
    }
}
