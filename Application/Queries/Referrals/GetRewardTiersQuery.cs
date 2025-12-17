using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Enums;
using MediatR;

namespace Application.Queries.Referrals;

/// <summary>
/// Query to get all reward tiers (Admin only)
/// </summary>
[Authorize(AuthorizationMethod.Read, AuthorizationResource.Referrals)]
public class GetRewardTiersQuery : IRequest<GetRewardTiersResult>
{
}

public class GetRewardTiersResult
{
    public bool Success { get; set; }
    public IEnumerable<RewardTierInfo> Tiers { get; set; } = new List<RewardTierInfo>();
    public string Message { get; set; } = string.Empty;
}

public class RewardTierInfo
{
    public Guid TierId { get; set; }
    public ServiceType ServiceType { get; set; }
    public decimal RewardAmount { get; set; }
    public bool IsActive { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class GetRewardTiersQueryHandler : IRequestHandler<GetRewardTiersQuery, GetRewardTiersResult>
{
    private readonly IReferralService _referralService;

    public GetRewardTiersQueryHandler(IReferralService referralService)
    {
        _referralService = referralService;
    }

    public async Task<GetRewardTiersResult> Handle(GetRewardTiersQuery request, CancellationToken cancellationToken)
    {
        var tiers = await _referralService.GetAllRewardTiersAsync();

        var tierInfos = tiers.Select(t => new RewardTierInfo
        {
            TierId = t.Id,
            ServiceType = t.ServiceType,
            RewardAmount = t.RewardAmount,
            IsActive = t.IsActive,
            Description = t.Description,
            CreatedAt = t.CreatedAt,
            UpdatedAt = t.UpdatedAt
        }).ToList();

        return new GetRewardTiersResult
        {
            Success = true,
            Tiers = tierInfos,
            Message = "Reward tiers retrieved successfully"
        };
    }
}
