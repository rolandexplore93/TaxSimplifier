using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Enums;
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
    [JsonIgnore]
    public Guid TierId { get; set; }

    public decimal? RewardAmount { get; set; }

    public ServiceType? ServiceType { get; set; }

    public bool? IsActive { get; set; }

    [MaxLength(200)]
    public string? Description { get; set; }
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
            .When(x => x.RewardAmount.HasValue)
            .WithMessage("Reward amount must be non-negative");

        RuleFor(x => x.ServiceType)
            .IsInEnum()
            .When(x => x.ServiceType.HasValue)
            .WithMessage("Invalid service type");

        RuleFor(x => x.Description)
            .MaximumLength(200)
            .When(x => !string.IsNullOrWhiteSpace(x.Description))
            .WithMessage("Description cannot exceed 200 characters");

        RuleFor(x => x)
            .Must(x => x.RewardAmount.HasValue ||
                x.ServiceType.HasValue ||
                x.IsActive.HasValue ||
                x.Description != null)
            .WithMessage("At least one field must be provided for update");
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
            request.ServiceType,
            request.IsActive,
            request.Description);

        return Unit.Value;
    }
}
