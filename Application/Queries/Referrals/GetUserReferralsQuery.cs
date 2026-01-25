//using Application.Interfaces;
//using Authorization.Attributes;
//using Authorization.Models;
//using Domain.Enums;
//using FluentValidation;
//using MediatR;

//namespace Application.Queries.Referrals;

///// <summary>
///// Get all referral bonus transactions for a user (grouped by referee)
///// </summary>
//[Authorize(AuthorizationMethod.Read, AuthorizationResource.Referrals)]
//public class GetUserReferralsQuery : IRequest<GetUserReferralsResult>
//{
//    public Guid UserId { get; set; }
//}

//public class GetUserReferralsResult
//{
//    public IEnumerable<ReferralInfo> Referrals { get; set; } = new List<ReferralInfo>();
//    public int TotalReferrals { get; set; }
//    public int ActiveReferrals { get; set; }
//}

//public class ReferralInfo
//{
//    public Guid RefereeId { get; set; }
//    public string ReferralCode { get; set; } = string.Empty;
//    public ReferralBonusType BonusType { get; set; }
//    public decimal BonusAmount { get; set; }
//    public ReferralTransactionStatus Status { get; set; }
//    public DateTime CreatedAt { get; set; }
//    public DateTime? CreditedAt { get; set; }
//}

//public class GetUserReferralsQueryValidator : AbstractValidator<GetUserReferralsQuery>
//{
//    public GetUserReferralsQueryValidator()
//    {
//        RuleFor(x => x.UserId)
//            .NotEmpty()
//            .WithMessage("User ID is required");//
//    }
//}

//public class GetUserReferralsQueryHandler : IRequestHandler<GetUserReferralsQuery, GetUserReferralsResult>
//{
//    private readonly IReferralService _referralService;
//    private readonly IReferralTrackingRepository _trackingRepository;

//    public GetUserReferralsQueryHandler(
//        IReferralService referralService,
//        IReferralTrackingRepository trackingRepository)
//    {
//        _referralService = referralService;
//        _trackingRepository = trackingRepository;
//    }

//    public async Task<GetUserReferralsResult> Handle(GetUserReferralsQuery request, CancellationToken cancellationToken)
//    {
//        var transactions = await _referralService.GetUserBonusTransactionsAsync(request.UserId);

//        var referralInfos = transactions.Select(r => new ReferralInfo
//        {
//            RefereeId = r.ReferThisUser,
//            ReferralCode = r.ReferralCode,
//            BonusType = r.ReferralBonusType,
//            BonusAmount = r.BonusAmountEarned,
//            Status = r.Status,
//            CreatedAt = r.CreatedAt,
//            CreditedAt = r.BonusCreditedAt
//        }).ToList();

//        var totalReferrals = await _trackingRepository.GetTotalReferralsCountAsync(request.UserId);
//        var activeReferrals = await _trackingRepository.GetActiveReferralsCountAsync(request.UserId);

//        return new GetUserReferralsResult
//        {
//            Referrals = referralInfos,
//            TotalReferrals = totalReferrals,
//            ActiveReferrals = activeReferrals
//        };
//    }
//}
