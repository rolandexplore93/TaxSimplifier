using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;

namespace Application.Commands.Auth;

// User can only verify 2FA for themselves
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Users, AllowOwnerAccess = true)]
public class Verify2FACommand : IRequest<bool>
{
    public Guid UserId { get; set; }
    public string Code { get; set; }
    public string Secret { get; set; }
}

public class Verify2FACommandValidator : AbstractValidator<Verify2FACommand>
{
    public Verify2FACommandValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.Code).NotEmpty().Length(6);
        RuleFor(x => x.Secret).NotEmpty();
    }
}

public class Verify2FACommandHandler : IRequestHandler<Verify2FACommand, bool>
{
    private readonly ITwoFactorService _twoFactorService;
    private readonly ILoggerManager _logger;

    public Verify2FACommandHandler(ITwoFactorService twoFactorService, ILoggerManager logger)
    {
        _twoFactorService = twoFactorService;
        _logger = logger;
    }

    public async Task<bool> Handle(Verify2FACommand request, CancellationToken cancellationToken)
    {
        try
        {
            var isValid = _twoFactorService.ValidateTwoFactorCode(request.Secret, request.Code);

            if (isValid)
            {
                await _twoFactorService.EnableTwoFactorAsync(request.UserId, request.Secret);
                _logger.LogInfo("2FA verified and enabled for user {UserId}", request.UserId);
            }
            else
            {
                _logger.LogWarning("Invalid 2FA code for user {UserId}", request.UserId);
            }

            return isValid;
        }
        catch (Exception ex)
        {
            _logger.LogError("Error verifying 2FA for user {UserId}", ex, request.UserId);
            return false;
        }
    }
}
