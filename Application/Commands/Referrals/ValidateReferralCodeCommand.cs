using Application.Interfaces;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Commands.Referrals;

/// <summary>
/// Command to validate a referral code
/// This class now serves as BOTH the DTO and Command (eliminating ValidateReferralCodeRequest duplication)
/// </summary>
public class ValidateReferralCodeCommand : IRequest<ValidateReferralCodeResult>
{
    [Required(ErrorMessage = "Referral code is required")]
    [StringLength(8, MinimumLength = 8, ErrorMessage = "Referral code must be 8 characters")]
    public string Code { get; set; } = string.Empty;
}

public class ValidateReferralCodeResult
{
    public bool IsValid { get; set; }
    public Guid? ReferralCodeId { get; set; }
    public Guid? ReferrerId { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class ValidateReferralCodeCommandValidator : AbstractValidator<ValidateReferralCodeCommand>
{
    public ValidateReferralCodeCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty()
            .WithMessage("Referral code is required")
            .Length(8)
            .WithMessage("Referral code must be 8 characters");
    }
}

public class ValidateReferralCodeCommandHandler : IRequestHandler<ValidateReferralCodeCommand, ValidateReferralCodeResult>
{
    private readonly IReferralService _referralService;

    public ValidateReferralCodeCommandHandler(IReferralService referralService)
    {
        _referralService = referralService;
    }

    public async Task<ValidateReferralCodeResult> Handle(ValidateReferralCodeCommand request, CancellationToken cancellationToken)
    {
        var referralCode = await _referralService.ValidateReferralCodeAsync(request.Code);

        if (referralCode == null)
        {
            return new ValidateReferralCodeResult
            {
                IsValid = false,
                Message = "Invalid or expired referral code"
            };
        }

        if (!referralCode.IsValid())
        {
            return new ValidateReferralCodeResult
            {
                IsValid = false,
                Message = "This referral code has expired or reached its usage limit"
            };
        }

        return new ValidateReferralCodeResult
        {
            IsValid = true,
            ReferralCodeId = referralCode.Id,
            ReferrerId = referralCode.UserId,
            Message = "Referral code is valid"
        };
    }
}
