using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Entities;
using FluentValidation;
using MediatR;

namespace Application.Commands.Referrals;

/// <summary>
/// Command to generate a referral code for a user
/// </summary>
[Authorize(AuthorizationMethod.Write, AuthorizationResource.Referrals)]
public class GenerateReferralCodeCommand : IRequest<GenerateReferralCodeResult>
{
    public Guid UserId { get; set; }
}

public class GenerateReferralCodeResult
{
    public bool Success { get; set; }
    public string? Code { get; set; }
    public string Message { get; set; } = string.Empty;
    public IEnumerable<string> Errors { get; set; } = new List<string>();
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
        try
        {
            // Check if user already has a code
            var existingCode = await _referralService.GetUserReferralCodeAsync(request.UserId);
            if (existingCode != null)
            {
                return new GenerateReferralCodeResult
                {
                    Success = true,
                    Code = existingCode.Code,
                    Message = "User already has a referral code"
                };
            }

            // Generate new code
            var referralCode = await _referralService.GenerateReferralCodeAsync(request.UserId);

            return new GenerateReferralCodeResult
            {
                Success = true,
                Code = referralCode.Code,
                Message = "Referral code generated successfully"
            };
        }
        catch (Exception ex)
        {
            return new GenerateReferralCodeResult
            {
                Success = false,
                Message = "Failed to generate referral code",
                Errors = new[] { ex.Message }
            };
        }
    }
}
