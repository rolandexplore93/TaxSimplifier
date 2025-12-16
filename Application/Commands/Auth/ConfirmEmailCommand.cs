using Application.Common.Logging;
using Application.Interfaces;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Commands.Auth;

public class ConfirmEmailCommand : IRequest<ConfirmEmailResult>
{
    public string EncryptedUserId { get; set; }
    public string Token { get; set; }
}

public class ConfirmEmailResult
{
    public bool Success { get; set; }
    public string FirstName { get; set; }
    public string LastName { get; set; }
    public string Email { get; set; }
    public RegistrationPath? FromPath { get; set; }
    public IEnumerable<string> Roles { get; set; } = new List<string>();
}

public class ConfirmEmailCommandValidator : AbstractValidator<ConfirmEmailCommand>
{
    public ConfirmEmailCommandValidator()
    {
        RuleFor(x => x.EncryptedUserId)
            .NotEmpty()
            .WithMessage("Encrypted user ID is required");

        RuleFor(x => x.Token)
            .NotEmpty()
            .WithMessage("Email confirmation token is required");
    }
}

public class ConfirmEmailCommandHandler : IRequestHandler<ConfirmEmailCommand, ConfirmEmailResult>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public ConfirmEmailCommandHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<ConfirmEmailResult> Handle(ConfirmEmailCommand request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Email confirmation attempt for user: {UserId}", request.EncryptedUserId);

        try
        {
            var result = await _userIdentityService.ConfirmEmailAsync(request.EncryptedUserId, request.Token);

            if (result.Success)
            {
                _loggerManager.LogInfo("Email confirmed successfully for user: {UserId}", request.EncryptedUserId);
            }
            else
            {
                _loggerManager.LogWarning("Email confirmation failed for user: {UserId}", request.EncryptedUserId);
            }

            return result;
        }
        catch (Exception ex)
        {
            _loggerManager.LogError("Error during email confirmation for user {UserId}", ex, request.EncryptedUserId);
            return new ConfirmEmailResult { Success = false };
        }
    }
}
