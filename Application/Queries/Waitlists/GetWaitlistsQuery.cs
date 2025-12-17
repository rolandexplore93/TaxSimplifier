using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Entities;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Queries.Waitlists;

/// <summary>
/// Query to get waitlists with filtering and pagination
/// This class now serves as BOTH the DTO and Query (eliminating GetWaitlistsRequest duplication)
/// </summary>
// Authenticated users can view waitlists
[Authorize(AuthorizationMethod.Read, AuthorizationResource.Waitlists)]
public class GetWaitlistsQuery : IRequest<GetWaitlistsResult>
{
    /// <summary>
    /// Filter waitlists by email (partial match)
    /// </summary>
    [EmailAddress]
    public string? EmailFilter { get; set; }

    /// <summary>
    /// Filter waitlists created from this date
    /// </summary>
    public DateTime? FromDate { get; set; }

    /// <summary>
    /// Filter waitlists created up to this date
    /// </summary>
    public DateTime? ToDate { get; set; }

    /// <summary>
    /// Page number (default: 1)
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "Page number must be at least 1")]
    public int PageNumber { get; set; } = 1;

    /// <summary>
    /// Page size (default: 100, max: 1000)
    /// </summary>
    [Range(1, 1000, ErrorMessage = "Page size must be between 1 and 1000")]
    public int PageSize { get; set; } = 100;
}

public class GetWaitlistsResult
{
    public IEnumerable<Waitlist> Waitlists { get; set; } = new List<Waitlist>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}

public class GetWaitlistsQueryValidator : AbstractValidator<GetWaitlistsQuery>
{
    public GetWaitlistsQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0");

        RuleFor(x => x.PageSize)
            .GreaterThan(0)
            .WithMessage("Page size must be greater than 0")
            .LessThanOrEqualTo(1000)
            .WithMessage("Page size cannot exceed 1000");

        RuleFor(x => x.FromDate)
            .LessThanOrEqualTo(x => x.ToDate ?? DateTime.MaxValue)
            .When(x => x.FromDate.HasValue && x.ToDate.HasValue)
            .WithMessage("FromDate must be before or equal to ToDate");
    }
}

public class GetWaitlistsQueryHandler : IRequestHandler<GetWaitlistsQuery, GetWaitlistsResult>
{
    private readonly IWaitlistRepository _waitlistRepository;

    public GetWaitlistsQueryHandler(IWaitlistRepository waitlistRepository)
    {
        _waitlistRepository = waitlistRepository;
    }

    public async Task<GetWaitlistsResult> Handle(GetWaitlistsQuery request, CancellationToken cancellationToken)
    {
        // Get all waitlists
        var allWaitlists = await _waitlistRepository.GetAllAsync();

        // Apply filters
        var filteredWaitlists = allWaitlists.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(request.EmailFilter))
        {
            var emailFilterLower = request.EmailFilter.Trim().ToLowerInvariant();
            filteredWaitlists = filteredWaitlists.Where(w => 
            w.Email.ToLowerInvariant().Contains(emailFilterLower));
        }

        if (request.FromDate.HasValue)
        {
            filteredWaitlists = filteredWaitlists.Where(w => 
            w.CreatedOn >= request.FromDate.Value);
        }

        if (request.ToDate.HasValue)
        {
            filteredWaitlists = filteredWaitlists.Where(w => 
            w.CreatedOn <= request.ToDate.Value);
        }

        // Order by creation date (most recent first)
        filteredWaitlists = filteredWaitlists.OrderByDescending(w => w.CreatedOn);

        var totalCount = filteredWaitlists.Count();

        // Apply pagination
       var paginatedWaitlists = filteredWaitlists
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .ToList();

        return new GetWaitlistsResult
        {
            Waitlists = paginatedWaitlists,
            TotalCount = totalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize
        };
    }
}
