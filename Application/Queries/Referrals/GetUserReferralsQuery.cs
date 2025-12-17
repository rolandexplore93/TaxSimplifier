using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;

namespace Application.Queries.Referrals;

/// <summary>
/// Query to get all referrals for a user
/// </summary>
[Authorize(AuthorizationMethod.Read, AuthorizationResource.Referrals)]
public class GetUserReferralsQuery : IRequest<GetUserReferralsResult>
{
    public Guid UserId { get; set; }
}

public class GetUserReferralsResult
{
    public bool Success { get; set; }
    public IEnumerable<ReferralInfo> Referrals { get; set; } = new List<ReferralInfo>();
    public int TotalReferrals { get; set; }
    public int ActiveReferrals { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class ReferralInfo
{
    public Guid RefereeId { get; set; }
    public string ReferralCode { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
    public DateTime? AccountActivatedAt { get; set; }
    public DateTime? FirstSubscriptionAt { get; set; }
    public decimal TotalBonusEarned { get; set; }
    public int TotalSubscriptionCount { get; set; }
    public bool ActivationBonusCredited { get; set; }
}

public class GetUserReferralsQueryValidator : AbstractValidator<GetUserReferralsQuery>
{
    public GetUserReferralsQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");
    }
}

public class GetUserReferralsQueryHandler : IRequestHandler<GetUserReferralsQuery, GetUserReferralsResult>
{
    private readonly IReferralService _referralService;

    public GetUserReferralsQueryHandler(IReferralService referralService)
    {
        _referralService = referralService;
    }

    public async Task<GetUserReferralsResult> Handle(GetUserReferralsQuery request, CancellationToken cancellationToken)
    {
        var referrals = await _referralService.GetUserReferralsAsync(request.UserId);

        var referralInfos = referrals.Select(r => new ReferralInfo
        {
            RefereeId = r.RefereeId,
            ReferralCode = r.ReferralCode,
            CreatedAt = r.CreatedAt,
            AccountActivatedAt = r.AccountActivatedAt,
            FirstSubscriptionAt = r.FirstSubscriptionAt,
            TotalBonusEarned = r.TotalBonusEarned,
            TotalSubscriptionCount = r.TotalSubscriptionCount,
            ActivationBonusCredited = r.ActivationBonusCredited
        }).ToList();

        return new GetUserReferralsResult
        {
            Success = true,
            Referrals = referralInfos,
            TotalReferrals = referralInfos.Count,
            ActiveReferrals = referralInfos.Count(r => r.FirstSubscriptionAt.HasValue),
            Message = "Referrals retrieved successfully"
        };
    }
}
