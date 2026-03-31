using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.CouponCodes;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.CouponCodes)]
public class CreateCouponCodeCommand : IRequest<CouponCodeResult>
{
    [Required]
    [StringLength(20, MinimumLength = 8)]
    public string Code { get; set; } = string.Empty;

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

public class CreateCouponCodeCommandValidator : AbstractValidator<CreateCouponCodeCommand>
{
    public CreateCouponCodeCommandValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Coupon code is required")
            .MinimumLength(8).WithMessage("Coupon code must be at least 8 characters")
            .MaximumLength(20).WithMessage("Coupon code cannot exceed 20 characters")
            .Matches("^[A-Za-z0-9]+$").WithMessage("Coupon code must contain only alphanumeric characters");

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

public class CreateCouponCodeCommandHandler : IRequestHandler<CreateCouponCodeCommand, CouponCodeResult>
{
    private readonly ICouponCodeRepository _couponCodeRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public CreateCouponCodeCommandHandler(
        ICouponCodeRepository couponCodeRepository,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _couponCodeRepository = couponCodeRepository;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<CouponCodeResult> Handle(CreateCouponCodeCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        var code = request.Code.ToUpperInvariant();

        var codeExists = await _couponCodeRepository.CodeExistsAsync(code, cancellationToken);
        if (codeExists)
        {
            throw new DomainException(
                userMessage: "Coupon code already exists",
                logMessage: $"Coupon code {code} already exists",
                errorCode: ErrorCodes.ResourceAlreadyExists,
                statusCode: StatusCodes.Conflict);
        }

        var couponCode = new CouponCode
        {
            Id = UUID.CreateVersion7(),
            Code = code,
            DiscountType = request.DiscountType,
            DiscountValue = request.DiscountValue,
            ApplicableService = request.ApplicableService,
            ValidFrom = request.ValidFrom,
            ValidTo = request.ValidTo,
            MaxUsage = request.MaxUsage,
            UsagePerUser = request.UsagePerUser,
            CurrentUsageCount = 0,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        await _couponCodeRepository.CreateAsync(couponCode);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.COUPON_CODE_CREATED,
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
        var isUsable = couponCode.IsActive && !isExpired && couponCode.ValidFrom <= now;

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
