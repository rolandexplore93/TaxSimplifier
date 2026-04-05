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
public class UpdateCouponCodeCommand : IRequest<CouponCodeResult>
{
    [JsonIgnore]
    public Guid Id { get; set; }

    public string? Code { get; set; }

    public DiscountType? DiscountType { get; set; }

    public decimal? DiscountValue { get; set; }

    public ServiceType? ApplicableService { get; set; }

    public DateTime? ValidFrom { get; set; }

    public DateTime? ValidTo { get; set; }

    public int? MaxUsage { get; set; }

    public int? UsagePerUser { get; set; }

    [JsonIgnore]
    public Guid? UserId { get; set; }

    [JsonIgnore]
    public string? UserEmail { get; set; }

    [JsonIgnore]
    public List<string>? Roles { get; set; }
}

public class UpdateCouponCodeCommandValidator : AbstractValidator<UpdateCouponCodeCommand>
{
    public UpdateCouponCodeCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Coupon code ID is required");

        RuleFor(x => x.Code)
            .MinimumLength(8).WithMessage("Code must be at least 8 characters")
            .MaximumLength(20).WithMessage("Code cannot exceed 20 characters")
            .Matches(@"^[A-Z0-9]+$").WithMessage("Code must contain only uppercase letters and numbers")
            .When(x => !string.IsNullOrWhiteSpace(x.Code));

        RuleFor(x => x.DiscountType)
            .IsInEnum().WithMessage("Invalid discount type")
            .When(x => x.DiscountType.HasValue);

        RuleFor(x => x.DiscountValue)
            .GreaterThan(0).WithMessage("Discount value must be greater than 0")
            .When(x => x.DiscountValue.HasValue);

        RuleFor(x => x)
            .Must(x => !x.DiscountType.HasValue || x.DiscountType != Domain.Enums.DiscountType.Percentage || !x.DiscountValue.HasValue || x.DiscountValue <= 100)
            .WithMessage("Percentage discount cannot exceed 100%");

        RuleFor(x => x.ApplicableService)
            .IsInEnum().WithMessage("Invalid service type")
            .When(x => x.ApplicableService.HasValue);

        RuleFor(x => x.ValidTo)
            .GreaterThan(x => x.ValidFrom!.Value)
            .When(x => x.ValidFrom.HasValue && x.ValidTo.HasValue)
            .WithMessage("Valid to date must be after valid from date");

        RuleFor(x => x.MaxUsage)
            .GreaterThan(0).When(x => x.MaxUsage.HasValue)
            .WithMessage("Max usage must be greater than 0");

        RuleFor(x => x.UsagePerUser)
            .GreaterThan(0).When(x => x.UsagePerUser.HasValue)
            .WithMessage("Usage per user must be greater than 0");

        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.Code) ||
                x.DiscountType.HasValue ||
                x.DiscountValue.HasValue ||
                x.ApplicableService.HasValue ||
                x.ValidFrom.HasValue ||
                x.ValidTo.HasValue ||
                x.MaxUsage.HasValue ||
                x.UsagePerUser.HasValue)
            .WithMessage("At least one field must be provided for update");
    }
}

public class UpdateCouponCodeCommandHandler : IRequestHandler<UpdateCouponCodeCommand, CouponCodeResult>
{
    private readonly ICouponCodeRepository _couponCodeRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public UpdateCouponCodeCommandHandler(
        ICouponCodeRepository couponCodeRepository,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _couponCodeRepository = couponCodeRepository;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<CouponCodeResult> Handle(UpdateCouponCodeCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        var couponCode = await _couponCodeRepository.GetByIdAsync(request.Id);
        if (couponCode == null)
        {
            throw new DomainException(
                userMessage: UserMessages.CouponCodeNotFound,
                logMessage: $"Coupon code with ID {request.Id} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        if (!string.IsNullOrWhiteSpace(request.Code)) couponCode.Code = request.Code.Trim().ToUpperInvariant();
        if (request.DiscountType.HasValue) couponCode.DiscountType = request.DiscountType.Value;
        if (request.DiscountValue.HasValue) couponCode.DiscountValue = request.DiscountValue.Value;
        if (request.ApplicableService.HasValue) couponCode.ApplicableService = request.ApplicableService.Value;
        if (request.ValidFrom.HasValue) couponCode.ValidFrom = request.ValidFrom.Value;
        if (request.ValidTo.HasValue) couponCode.ValidTo = request.ValidTo.Value;
        if (request.MaxUsage.HasValue) couponCode.MaxUsage = request.MaxUsage.Value;
        if (request.UsagePerUser.HasValue) couponCode.UsagePerUser = request.UsagePerUser.Value;
        couponCode.ModifiedAt = DateTime.UtcNow;

        await _couponCodeRepository.UpdateAsync(couponCode);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.COUPON_CODE_UPDATED,
            request.UserId,
            request.UserEmail,
            request.Roles,
            userContext?.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Information);

        var now = DateTime.UtcNow;
        var isExpired = couponCode.ValidTo < now;
        var hasReachedMaxUsage = couponCode.MaxUsage.HasValue && couponCode.CurrentUsageCount >= couponCode.MaxUsage.Value;
        var isUsable = couponCode.IsActive && !isExpired && !hasReachedMaxUsage && couponCode.ValidFrom <= now;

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
            IsUsable = isUsable,
            CreatedAt = couponCode.CreatedAt,
            ModifiedAt = couponCode.ModifiedAt
        };
    }
}
