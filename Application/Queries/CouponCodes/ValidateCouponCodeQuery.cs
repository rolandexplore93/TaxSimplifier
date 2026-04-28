using Application.Interfaces;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Queries.CouponCodes;

public class ValidateCouponCodeQuery : IRequest<CouponValidationQueryResult>
{
    public string Code { get; set; } = string.Empty;

    /// <summary>
    /// Optional service filter. When provided, validation checks the coupon is applicable to this service.
    /// </summary>
    public ServiceType? ApplicableService { get; set; }
}

public class CouponValidationQueryResult
{
    public bool IsValid { get; set; }
    public string Message { get; set; } = string.Empty;
    public string? Code { get; set; }
    public DiscountType? DiscountType { get; set; }
    public decimal? DiscountValue { get; set; }
    public ServiceType? ApplicableService { get; set; }
    public DateTime? ValidTo { get; set; }
}

public class ValidateCouponCodeQueryValidator : AbstractValidator<ValidateCouponCodeQuery>
{
    public ValidateCouponCodeQueryValidator()
    {
        RuleFor(x => x.Code)
            .NotEmpty().WithMessage("Coupon code is required")
            .MaximumLength(50).WithMessage("Coupon code cannot exceed 50 characters");
    }
}

public class ValidateCouponCodeQueryHandler : IRequestHandler<ValidateCouponCodeQuery, CouponValidationQueryResult>
{
    private readonly ICouponCodeRepository _couponCodeRepository;

    public ValidateCouponCodeQueryHandler(ICouponCodeRepository couponCodeRepository)
    {
        _couponCodeRepository = couponCodeRepository;
    }

    public async Task<CouponValidationQueryResult> Handle(ValidateCouponCodeQuery request, CancellationToken cancellationToken)
    {
        var normalizedCode = request.Code.Trim().ToUpperInvariant();
        var coupon = await _couponCodeRepository.GetByCodeAsync(normalizedCode, cancellationToken);
        if (coupon == null || !coupon.IsActive)
        {
            return new CouponValidationQueryResult
            {
                IsValid = false,
                Message = "Invalid or inactive coupon code"
            };
        }

        var now = DateTime.UtcNow;
        if (coupon.ValidFrom > now || coupon.ValidTo < now)
        {
            return new CouponValidationQueryResult
            {
                IsValid = false,
                Message = "Coupon code is expired or not yet valid"
            };
        }
        if (coupon.MaxUsage.HasValue && coupon.CurrentUsageCount >= coupon.MaxUsage.Value)
        {
            return new CouponValidationQueryResult
            {
                IsValid = false,
                Message = "Coupon usage limit has been reached"
            };
        }
        if (request.ApplicableService.HasValue && coupon.ApplicableService != request.ApplicableService.Value)
        {
            return new CouponValidationQueryResult
            {
                IsValid = false,
                Message = "Coupon is not applicable to this service"
            };
        }

        return new CouponValidationQueryResult
        {
            IsValid = true,
            Message = "Coupon code is valid",
            Code = normalizedCode,
            DiscountType = coupon.DiscountType,
            DiscountValue = coupon.DiscountValue,
            ApplicableService = coupon.ApplicableService,
            ValidTo = coupon.ValidTo
        };
    }
}
