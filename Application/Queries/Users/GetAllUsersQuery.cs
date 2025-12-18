using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Queries.Users;

/// <summary>
/// Query to get paginated list of users with filtering
/// </summary>
[Authorize(AuthorizationMethod.Read, AuthorizationResource.Users)]
public class GetAllUsersQuery : IRequest<GetAllUsersResult>
{
    /// <summary>
    /// Filter by email (partial match)
    /// </summary>
    [EmailAddress]
    [MaxLength(255)]
    public string? EmailFilter { get; set; }

    /// <summary>
    /// Filter by role (exact match)
    /// </summary>
    [MaxLength(50)]
    public string? RoleFilter { get; set; }

    /// <summary>
    /// Filter by active status
    /// </summary>
    public bool? IsActiveFilter { get; set; }

    /// <summary>
    /// Page number (default: 1)
    /// </summary>
    [Range(1, int.MaxValue, ErrorMessage = "Page number must be at least 1")]
    public int PageNumber { get; set; } = 1;

    /// <summary>
    /// Page size (default: 20, max: 100)
    /// </summary>
    [Range(1, 100, ErrorMessage = "Page size must be between 1 and 100")]
    public int PageSize { get; set; } = 20;
}

public class GetAllUsersResult
{
    public IEnumerable<UserSummary> Users { get; set; } = new List<UserSummary>();
    public int TotalCount { get; set; }
    public int PageNumber { get; set; }
    public int PageSize { get; set; }
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);
    public bool HasPreviousPage => PageNumber > 1;
    public bool HasNextPage => PageNumber < TotalPages;
}

public class UserSummary
{
    public Guid Id { get; set; }
    public string Email { get; set; } = string.Empty;
    public string FirstName { get; set; } = string.Empty;
    public string LastName { get; set; } = string.Empty;
    public string FullName => $"{FirstName} {LastName}";
    public string? PhoneNumber { get; set; }
    public bool EmailConfirmed { get; set; }
    public bool PhoneNumberConfirmed { get; set; }
    public bool TwoFactorEnabled { get; set; }
    public bool IsActive { get; set; }
    public IEnumerable<string> Roles { get; set; } = new List<string>();
    public DateTime CreatedAt { get; set; }
    public DateTime? LastLoginAt { get; set; }
}

public class GetAllUsersQueryValidator : AbstractValidator<GetAllUsersQuery>
{
    public GetAllUsersQueryValidator()
    {
        RuleFor(x => x.PageNumber)
            .GreaterThan(0)
            .WithMessage("Page number must be greater than 0");

        RuleFor(x => x.PageSize)
            .GreaterThan(0)
            .WithMessage("Page size must be greater than 0")
            .LessThanOrEqualTo(100)
            .WithMessage("Page size cannot exceed 100");

        RuleFor(x => x.EmailFilter)
            .EmailAddress()
            .When(x => !string.IsNullOrWhiteSpace(x.EmailFilter))
            .WithMessage("Invalid email format");

        RuleFor(x => x.RoleFilter)
            .MaximumLength(50)
            .When(x => !string.IsNullOrWhiteSpace(x.RoleFilter));
    }
}

public class GetAllUsersQueryHandler : IRequestHandler<GetAllUsersQuery, GetAllUsersResult>
{
    private readonly IUserIdentityService _userIdentityService;

    public GetAllUsersQueryHandler(IUserIdentityService userIdentityService)
    {
        _userIdentityService = userIdentityService;
    }

    public async Task<GetAllUsersResult> Handle(GetAllUsersQuery request, CancellationToken cancellationToken)
    {
        // Get all users
        var allUsers = await _userIdentityService.GetAllUsersAsync();

        // Apply filters
        var filteredUsers = allUsers.AsEnumerable();

        if (!string.IsNullOrWhiteSpace(request.EmailFilter))
        {
            var emailFilterLower = request.EmailFilter.Trim().ToLowerInvariant();
            filteredUsers = filteredUsers.Where(u =>
                u.Email.ToLowerInvariant().Contains(emailFilterLower));
        }

        if (!string.IsNullOrWhiteSpace(request.RoleFilter))
        {
            var roleFilterLower = request.RoleFilter.Trim().ToLowerInvariant();
            filteredUsers = filteredUsers.Where(u =>
                u.Roles.Any(r => r.ToLowerInvariant() == roleFilterLower));
        }

        if (request.IsActiveFilter.HasValue)
        {
            filteredUsers = filteredUsers.Where(u =>
                  u.IsActive == request.IsActiveFilter.Value);
        }

        // Order by creation date (most recent first)
        filteredUsers = filteredUsers.OrderByDescending(u => u.CreatedAt);

        var totalCount = filteredUsers.Count();

        // Apply pagination
        var paginatedUsers = filteredUsers
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(u => new UserSummary
            {
                Id = u.Id,
                Email = u.Email,
                FirstName = u.FirstName,
                LastName = u.LastName,
                PhoneNumber = u.PhoneNumber,
                EmailConfirmed = u.EmailConfirmed,
                PhoneNumberConfirmed = u.PhoneNumberConfirmed,
                TwoFactorEnabled = u.TwoFactorEnabled,
                IsActive = u.IsActive,
                Roles = u.Roles,
                CreatedAt = u.CreatedAt
            })
            .ToList();

        return new GetAllUsersResult
        {
            Users = paginatedUsers,
            TotalCount = totalCount,
            PageNumber = request.PageNumber,
            PageSize = request.PageSize
        };
    }
}
