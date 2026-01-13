using Application.Commands.CouponCodes;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Queries.CouponCodes;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.CouponCodes)]
public class GetCouponCodesQuery : IRequest<GetCouponCodesResult>
{
    public Guid? Id { get; set; }
    public string? Code { get; set; }
    public DiscountType? DiscountType { get; set; }
    public ServiceType? ApplicableService { get; set; }
    public bool? IsActive { get; set; }
    public bool? IsExpired { get; set; }
    public DateTime? ValidFromStart { get; set; }
    public DateTime? ValidFromEnd { get; set; }
    public DateTime? ValidToStart { get; set; }
    public DateTime? ValidToEnd { get; set; }
    public int PageNumber { get; set; } = 1;
    public int PageSize { get; set; } = 50;
}

public class GetCouponCodesResult
{
    public List<CouponCodeResult> Items { get; set; } = new();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages { get; set; }
    public bool HasPreviousPage { get; set; }
    public bool HasNextPage { get; set; }
}

public class GetCouponCodesQueryValidator : AbstractValidator<GetCouponCodesQuery>
{
    public GetCouponCodesQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0).WithMessage("Page number must be greater than 0");

        RuleFor(x => x.PageSize)
            .GreaterThan(0).WithMessage("Page size must be greater than 0")
            .LessThanOrEqualTo(100).WithMessage("Page size cannot exceed 100");

        RuleFor(x => x.Code)
            .MaximumLength(50).When(x => !string.IsNullOrWhiteSpace(x.Code))
            .WithMessage("Code cannot exceed 50 characters");

        RuleFor(x => x.ValidFromEnd)
            .GreaterThanOrEqualTo(x => x.ValidFromStart)
            .When(x => x.ValidFromStart.HasValue && x.ValidFromEnd.HasValue)
            .WithMessage("ValidFromEnd must be greater than or equal to ValidFromStart");

        RuleFor(x => x.ValidToEnd)
            .GreaterThanOrEqualTo(x => x.ValidToStart)
            .When(x => x.ValidToStart.HasValue && x.ValidToEnd.HasValue)
            .WithMessage("ValidToEnd must be greater than or equal to ValidToStart");
    }
}

public class GetCouponCodesQueryHandler : IRequestHandler<GetCouponCodesQuery, GetCouponCodesResult>
{
    private readonly ICouponCodeRepository _couponCodeRepository;

    public GetCouponCodesQueryHandler(ICouponCodeRepository couponCodeRepository)
    {
        _couponCodeRepository = couponCodeRepository;
    }

    public async Task<GetCouponCodesResult> Handle(GetCouponCodesQuery request, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;

        // If searching by specific ID
        if (request.Id.HasValue)
        {
            var coupon = await _couponCodeRepository.GetByIdAsync(request.Id.Value);
            if (coupon == null)
            {
                return new GetCouponCodesResult
                {
                    Items = new List<CouponCodeResult>(),
                    TotalCount = 0,
                    PageNumber = request.PageNumber,
                    PageSize = request.PageSize,
                    TotalPages = 0,
                    HasPreviousPage = false,
                    HasNextPage = false
                };
            }

            return new GetCouponCodesResult
            {
                Items = new List<CouponCodeResult> { MapToResult(coupon, now) },
                TotalCount = 1,
                PageNumber = 1,
                PageSize = request.PageSize,
                TotalPages = 1,
                HasPreviousPage = false,
                HasNextPage = false
            };
        }

        // If searching by specific code
        if (!string.IsNullOrWhiteSpace(request.Code))
        {
            var coupon = await _couponCodeRepository.GetByCodeAsync(request.Code.ToUpperInvariant(), cancellationToken);
            if (coupon == null)
            {
                return new GetCouponCodesResult
                {
                    Items = new List<CouponCodeResult>(),
                    TotalCount = 0,
                    PageNumber = request.PageNumber,
                    PageSize = request.PageSize,
                    TotalPages = 0,
                    HasPreviousPage = false,
                    HasNextPage = false
                };
            }

            return new GetCouponCodesResult
            {
                Items = new List<CouponCodeResult> { MapToResult(coupon, now) },
                TotalCount = 1,
                PageNumber = 1,
                PageSize = request.PageSize,
                TotalPages = 1,
                HasPreviousPage = false,
                HasNextPage = false
            };
        }

        // Build filter for paginated query
        var (items, totalCount) = await _couponCodeRepository.GetPagedAsync(
            request.PageNumber,
            request.PageSize,
            c => (!request.DiscountType.HasValue || c.DiscountType == request.DiscountType.Value)
                && (!request.ApplicableService.HasValue || c.ApplicableService == request.ApplicableService.Value)
                && (!request.IsActive.HasValue || c.IsActive == request.IsActive.Value)
                && (!request.IsExpired.HasValue || (request.IsExpired.Value ? c.ValidTo < now : c.ValidTo >= now))
                && (!request.ValidFromStart.HasValue || c.ValidFrom >= request.ValidFromStart.Value)
                && (!request.ValidFromEnd.HasValue || c.ValidFrom <= request.ValidFromEnd.Value)
                && (!request.ValidToStart.HasValue || c.ValidTo >= request.ValidToStart.Value)
                && (!request.ValidToEnd.HasValue || c.ValidTo <= request.ValidToEnd.Value),
            cancellationToken);

        var totalPages = (int)Math.Ceiling(totalCount / (double)request.PageSize);

        return new GetCouponCodesResult
        {
            Items = items.Select(c => MapToResult(c, now)).ToList(),
            TotalCount = totalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize,
            TotalPages = totalPages,
            HasPreviousPage = request.PageNumber > 1,
            HasNextPage = request.PageNumber < totalPages
        };
    }

    private static CouponCodeResult MapToResult(CouponCode coupon, DateTime now)
    {
        var isExpired = coupon.ValidTo < now;
        var hasReachedMaxUsage = coupon.MaxUsage.HasValue && coupon.CurrentUsageCount >= coupon.MaxUsage.Value;
        var isUsable = coupon.IsActive && !isExpired && !hasReachedMaxUsage && coupon.ValidFrom <= now;

        return new CouponCodeResult
        {
            Id = coupon.Id,
            Code = coupon.Code,
            DiscountType = coupon.DiscountType,
            DiscountValue = coupon.DiscountValue,
            ApplicableService = coupon.ApplicableService,
            ValidFrom = coupon.ValidFrom,
            ValidTo = coupon.ValidTo,
            MaxUsage = coupon.MaxUsage,
            UsagePerUser = coupon.UsagePerUser,
            CurrentUsageCount = coupon.CurrentUsageCount,
            IsActive = coupon.IsActive,
            IsExpired = isExpired,
            IsUsable = isUsable,
            CreatedAt = coupon.CreatedAt,
            ModifiedAt = coupon.ModifiedAt
        };
    }
}
