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
public class DeactivateCouponCodeCommand : IRequest<string>
{
    [JsonIgnore]
    public Guid? Id { get; set; }

    [JsonIgnore]
    public string? Code { get; set; }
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

public class DeactivateCouponCodeCommandHandler : IRequestHandler<DeactivateCouponCodeCommand, string>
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

    public async Task<string> Handle(DeactivateCouponCodeCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(UserMessages.Unauthenticated, "DeactivateCouponCode: UserId is null", ErrorCodes.UnauthorizedAccess, StatusCodes.Unauthorized);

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
            throw new DomainException(UserMessages.CouponCodeNotFound, $"Coupon code not found - ID: {request.Id}, Code: {request.Code}", ErrorCodes.ResourceNotFound, StatusCodes.NotFound);

        if (!couponCode.IsActive)
            throw new DomainException("Coupon code is already deactivated", $"Coupon code {couponCode.Code} is already deactivated", ErrorCodes.InvalidOperation, StatusCodes.Conflict);

        couponCode.IsActive = false;
        couponCode.ModifiedAt = DateTime.UtcNow;

        await _couponCodeRepository.UpdateAsync(couponCode);

        _ = _auditService.LogWithPayloadAsync(
            AuditActionTags.COUPON_CODE_DEACTIVATED,
            userId,
            userContext?.Email,
            userContext?.Roles,
            userContext?.IpAddress,
            null,
            null,
            new { couponCode.Id, couponCode.Code },
            AuditSeverity.Warning);

        return $"Coupon code {couponCode.Code} deactivated successfully";
    }
}
