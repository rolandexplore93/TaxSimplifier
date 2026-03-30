using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Commands.CouponCodes;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.CouponCodes)]
public class DeactivateCouponCodeCommand : IRequest<CouponCodeResult>
{
    [JsonIgnore]
    public Guid? Id { get; set; }

    [JsonIgnore]
    public string? Code { get; set; }

    [JsonIgnore]
    public Guid? UserId { get; set; }

    [JsonIgnore]
    public string? UserEmail { get; set; }

    [JsonIgnore]
    public List<string>? Roles { get; set; }
}

public class DeactivateCouponCodeCommandValidator : AbstractValidator<DeactivateCouponCodeCommand>
{
    public DeactivateCouponCodeCommandValidator()
    {
        RuleFor(x => x)
            .Must(x => x.Id.HasValue || !string.IsNullOrWhiteSpace(x.Code))
            .WithMessage("Either coupon code ID or code name is required");
    }
}

public class DeactivateCouponCodeCommandHandler : IRequestHandler<DeactivateCouponCodeCommand, CouponCodeResult>
{
    private readonly ICouponCodeRepository _couponCodeRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public DeactivateCouponCodeCommandHandler(
        ICouponCodeRepository couponCodeRepository,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _couponCodeRepository = couponCodeRepository;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<CouponCodeResult> Handle(DeactivateCouponCodeCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        CouponCode? couponCode = null;

        if (request.Id.HasValue)
        {
            couponCode = await _couponCodeRepository.GetByIdAsync(request.Id.Value);
        }
        else if (!string.IsNullOrWhiteSpace(request.Code))
        {
            couponCode = await _couponCodeRepository.GetByCodeAsync(request.Code.ToUpperInvariant(), cancellationToken);
        }

        if (couponCode == null)
        {
            throw new DomainException(
                userMessage: "Coupon code not found",
                logMessage: $"Coupon code not found - ID: {request.Id}, Code: {request.Code}",
                errorCode: ErrorCodes.CouponCodeNotFound,
                statusCode: StatusCodes.NotFound);
        }

        if (!couponCode.IsActive)
        {
            throw new DomainException(
                userMessage: "Coupon code is already deactivated",
                logMessage: $"Coupon code {couponCode.Code} is already deactivated",
                errorCode: ErrorCodes.CouponCodeAlreadyDeactivated,
                statusCode: StatusCodes.Conflict);
        }

        couponCode.IsActive = false;
        couponCode.ModifiedAt = DateTime.UtcNow;

        await _couponCodeRepository.UpdateAsync(couponCode);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.COUPON_CODE_DEACTIVATED,
            request.UserId,
            request.UserEmail,
            request.Roles,
            userContext?.IpAddress,
            null,
            null,
            new { couponCode.Id, couponCode.Code },
            AuditSeverity.Warning);

        var now = DateTime.UtcNow;
        var isExpired = couponCode.ValidTo < now;

        return new CouponCodeResult
        {
            Id = couponCode.Id,
            Code = couponCode.Code,
            DiscountType = couponCode.DiscountType,
            DiscountValue = couponCode.DiscountValue,
            ApplicableService = couponCode.ApplicableService,
            ValidFrom = couponCode.ValidFrom,
            ValidTo = couponCode.ValidTo,
            MaxUsage = couponCode.MaxUsage,
            UsagePerUser = couponCode.UsagePerUser,
            CurrentUsageCount = couponCode.CurrentUsageCount,
            IsActive = couponCode.IsActive,
            IsExpired = isExpired,
            IsUsable = false,
            CreatedAt = couponCode.CreatedAt,
            ModifiedAt = couponCode.ModifiedAt
        };
    }
}
