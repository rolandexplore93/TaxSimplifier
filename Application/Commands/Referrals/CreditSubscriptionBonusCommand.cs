//using Application.Interfaces;
//using Domain.Enums;
//using FluentValidation;
//using MediatR;
//using System.Text.Json.Serialization;

//namespace Application.Commands.Referrals;

//public class CreditSubscriptionBonusCommand : IRequest<decimal>
//{
//    public Guid ReferrerId { get; set; }
//    public Guid RefereeId { get; set; }
//    public string ReferralCode { get; set; } = string.Empty;
//    public ServiceType ServiceType { get; set; }
//    public Guid SubscriptionId { get; set; }
//    [JsonIgnore]
//    public string? IpAddress { get; set; }
//}

//public class CreditSubscriptionBonusCommandValidator : AbstractValidator<CreditSubscriptionBonusCommand>
//{
//    public CreditSubscriptionBonusCommandValidator()
//    {
//        RuleFor(x => x.ReferrerId)
//            .NotEmpty()
//            .WithMessage("Referrer ID is required");

//        RuleFor(x => x.RefereeId)
//            .NotEmpty()
//            .WithMessage("Referee ID is required");

//        RuleFor(x => x.ReferralCode)
//            .NotEmpty()
//            .WithMessage("Referral code is required");

//        RuleFor(x => x.SubscriptionId)
//            .NotEmpty()
//            .WithMessage("Subscription ID is required");

//        RuleFor(x => x.ServiceType)
//            .IsInEnum()
//            .WithMessage("Invalid service type");
//    }
//}

//public class CreditSubscriptionBonusCommandHandler : IRequestHandler<CreditSubscriptionBonusCommand, decimal>
//{
//    private readonly IReferralService _referralService;

//    public CreditSubscriptionBonusCommandHandler(IReferralService referralService)
//    {
//        _referralService = referralService;
//    }

//    public async Task<decimal> Handle(CreditSubscriptionBonusCommand request, CancellationToken cancellationToken)
//    {
//        await _referralService.CreditSubscriptionBonusAsync(
//            request.ReferrerId,
//            request.RefereeId,
//            request.ReferralCode,
//            request.ServiceType,
//            request.SubscriptionId);

//        var rewardTier = await _referralService.GetRewardTierAsync(request.ServiceType);

//        return rewardTier?.RewardAmount ?? 0;
//    }
//}
