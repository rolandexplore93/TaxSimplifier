using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Commands.Referrals;

/// <summary>
/// Command to generate a referral code for a user
/// </summary>
[Authorize(AuthorizationMethod.Write, AuthorizationResource.Referrals)]
public class GenerateReferralCodeCommand : IRequest<GenerateReferralCodeResult>
{
    public Guid UserId { get; set; }
    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class GenerateReferralCodeResult
{
    public string Code { get; set; }
}

public class GenerateReferralCodeCommandValidator : AbstractValidator<GenerateReferralCodeCommand>
{
    public GenerateReferralCodeCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");
    }
}

public class GenerateReferralCodeCommandHandler : IRequestHandler<GenerateReferralCodeCommand, GenerateReferralCodeResult>
{
    private readonly IReferralService _referralService;

    public GenerateReferralCodeCommandHandler(IReferralService referralService)
    {
        _referralService = referralService;
    }

    public async Task<GenerateReferralCodeResult> Handle(GenerateReferralCodeCommand request, CancellationToken cancellationToken)
    {
        var existingCode = await _referralService.GetUserReferralCodeAsync(request.UserId);
        if (existingCode != null)
        {
            return new GenerateReferralCodeResult
            {
                Code = existingCode.Code
            };
        }

        var referralCode = await _referralService.GenerateReferralCodeAsync(request.UserId);

        return new GenerateReferralCodeResult
        {
            Code = referralCode.Code
        };
    }
}
