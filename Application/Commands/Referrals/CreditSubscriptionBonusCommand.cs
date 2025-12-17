using Application.Interfaces;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Commands.Referrals;

/// <summary>
/// Command to credit subscription bonus when referee subscribes to a service
/// </summary>
public class CreditSubscriptionBonusCommand : IRequest<CreditBonusResult>
{
    public Guid RefereeId { get; set; }
    public ServiceType ServiceType { get; set; }
    public Guid SubscriptionId { get; set; }
}

public class CreditSubscriptionBonusCommandValidator : AbstractValidator<CreditSubscriptionBonusCommand>
{
    public CreditSubscriptionBonusCommandValidator()
    {
        RuleFor(x => x.RefereeId)
            .NotEmpty()
            .WithMessage("Referee ID is required");

        RuleFor(x => x.SubscriptionId)
            .NotEmpty()
            .WithMessage("Subscription ID is required");

        RuleFor(x => x.ServiceType)
            .IsInEnum()
            .WithMessage("Invalid service type");
    }
}

public class CreditSubscriptionBonusCommandHandler : IRequestHandler<CreditSubscriptionBonusCommand, CreditBonusResult>
{
    private readonly IReferralService _referralService;

    public CreditSubscriptionBonusCommandHandler(IReferralService referralService)
    {
        _referralService = referralService;
    }

    public async Task<CreditBonusResult> Handle(CreditSubscriptionBonusCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await _referralService.CreditSubscriptionBonusAsync(
                request.RefereeId,
                request.ServiceType,
                request.SubscriptionId);

            var rewardTier = await _referralService.GetRewardTierAsync(request.ServiceType);

            return new CreditBonusResult
            {
                Success = true,
                Amount = rewardTier?.RewardAmount ?? 0,
                Message = "Subscription bonus credited successfully"
            };
        }
        catch (InvalidOperationException ex)
        {
            return new CreditBonusResult
            {
                Success = false,
                Message = ex.Message
            };
        }
        catch (Exception ex)
        {
            return new CreditBonusResult
            {
                Success = false,
                Message = "Failed to credit subscription bonus",
                Errors = new[] { ex.Message }
            };
        }
    }
}
