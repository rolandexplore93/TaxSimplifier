using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Referrals;

/// <summary>
/// Command to update reward tier configuration (Admin only)
/// This class now serves as BOTH the DTO and Command (eliminating UpdateRewardTierRequest duplication)
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.Referrals)]
public class UpdateRewardTierCommand : IRequest<Unit>
{
    [JsonIgnore] // Set from route parameter
    public Guid TierId { get; set; }

    [Required]
    [Range(0, double.MaxValue, ErrorMessage = "Reward amount must be non-negative")]
    public decimal RewardAmount { get; set; }

    [Required]
    public bool IsActive { get; set; }
    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class UpdateRewardTierCommandValidator : AbstractValidator<UpdateRewardTierCommand>
{
    public UpdateRewardTierCommandValidator()
    {
        RuleFor(x => x.TierId)
            .NotEmpty()
            .WithMessage("Tier ID is required");

        RuleFor(x => x.RewardAmount)
            .GreaterThanOrEqualTo(0)
            .WithMessage("Reward amount must be non-negative");
    }
}

public class UpdateRewardTierCommandHandler : IRequestHandler<UpdateRewardTierCommand, Unit>
{
    private readonly IReferralService _referralService;

    public UpdateRewardTierCommandHandler(IReferralService referralService)
    {
        _referralService = referralService;
    }

    public async Task<Unit> Handle(UpdateRewardTierCommand request, CancellationToken cancellationToken)
    {
        await _referralService.UpdateRewardTierAsync(
            request.TierId,
            request.RewardAmount,
            request.IsActive);

        return Unit.Value;
    }
}
