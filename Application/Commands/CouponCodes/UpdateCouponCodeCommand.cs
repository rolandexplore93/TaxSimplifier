using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.CouponCodes;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.CouponCodes)]
public class UpdateCouponCodeCommand : IRequest<CouponCodeResult>
{
    [JsonIgnore]
    public Guid Id { get; set; }

    [Required]
    public DiscountType DiscountType { get; set; }

    [Required]
    [Range(0.01, double.MaxValue)]
    public decimal DiscountValue { get; set; }

    [Required]
    public ServiceType ApplicableService { get; set; }

    [Required]
    public DateTime ValidFrom { get; set; }

    [Required]
    public DateTime ValidTo { get; set; }

    [Range(1, int.MaxValue)]
    public int? MaxUsage { get; set; }

    [Range(1, int.MaxValue)]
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

        RuleFor(x => x.DiscountType)
            .IsInEnum().WithMessage("Invalid discount type");

        RuleFor(x => x.DiscountValue)
            .GreaterThan(0).WithMessage("Discount value must be greater than 0");

        RuleFor(x => x)
            .Must(x => x.DiscountType != DiscountType.Percentage || x.DiscountValue <= 100)
            .WithMessage("Percentage discount cannot exceed 100%");

        RuleFor(x => x.ApplicableService)
            .IsInEnum().WithMessage("Invalid service type");

        RuleFor(x => x.ValidFrom)
            .NotEmpty().WithMessage("Valid from date is required");

        RuleFor(x => x.ValidTo)
            .NotEmpty().WithMessage("Valid to date is required")
            .GreaterThan(x => x.ValidFrom).WithMessage("Valid to date must be after valid from date");

        RuleFor(x => x.MaxUsage)
            .GreaterThan(0).When(x => x.MaxUsage.HasValue)
            .WithMessage("Max usage must be greater than 0");

        RuleFor(x => x.UsagePerUser)
            .GreaterThan(0).When(x => x.UsagePerUser.HasValue)
            .WithMessage("Usage per user must be greater than 0");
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

        couponCode.DiscountType = request.DiscountType;
        couponCode.DiscountValue = request.DiscountValue;
        couponCode.ApplicableService = request.ApplicableService;
        couponCode.ValidFrom = request.ValidFrom;
        couponCode.ValidTo = request.ValidTo;
        couponCode.MaxUsage = request.MaxUsage;
        couponCode.UsagePerUser = request.UsagePerUser;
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
