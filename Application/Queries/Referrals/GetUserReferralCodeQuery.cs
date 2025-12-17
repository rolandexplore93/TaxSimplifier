using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;

namespace Application.Queries.Referrals;

/// <summary>
/// Query to get a user's referral code
/// </summary>
[Authorize(AuthorizationMethod.Read, AuthorizationResource.Referrals)]
public class GetUserReferralCodeQuery : IRequest<GetUserReferralCodeResult>
{
    public Guid UserId { get; set; }
}

public class GetUserReferralCodeResult
{
    public bool Success { get; set; }
    public string? Code { get; set; }
    public DateTime? CreatedAt { get; set; }
    public int TimesUsed { get; set; }
    public bool IsActive { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class GetUserReferralCodeQueryValidator : AbstractValidator<GetUserReferralCodeQuery>
{
    public GetUserReferralCodeQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");
    }
}

public class GetUserReferralCodeQueryHandler : IRequestHandler<GetUserReferralCodeQuery, GetUserReferralCodeResult>
{
    private readonly IReferralService _referralService;

    public GetUserReferralCodeQueryHandler(IReferralService referralService)
    {
        _referralService = referralService;
    }

    public async Task<GetUserReferralCodeResult> Handle(GetUserReferralCodeQuery request, CancellationToken cancellationToken)
    {
        var referralCode = await _referralService.GetUserReferralCodeAsync(request.UserId);

        if (referralCode == null)
        {
            return new GetUserReferralCodeResult
            {
                Success = false,
                Message = "No referral code found for this user"
            };
        }

        return new GetUserReferralCodeResult
        {
            Success = true,
            Code = referralCode.Code,
            CreatedAt = referralCode.CreatedAt,
            TimesUsed = referralCode.TimesUsed,
            IsActive = referralCode.IsActive,
            Message = "Referral code retrieved successfully"
        };
    }
}
