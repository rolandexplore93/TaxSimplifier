using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Queries.Users;

/// <summary>
/// Query to get a single user by ID (Admin view)
/// </summary>
[Authorize(AuthorizationMethod.Read, AuthorizationResource.Users)]
public class GetUserByIdQuery : IRequest<UserDetailsResult?>
{
    [Required]
    public Guid UserId { get; set; }
}

public class GetUserByIdQueryValidator : AbstractValidator<GetUserByIdQuery>
{
    public GetUserByIdQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");
    }
}

public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserDetailsResult?>
{
    private readonly IUserIdentityService _userIdentityService;

    public GetUserByIdQueryHandler(IUserIdentityService userIdentityService)
    {
        _userIdentityService = userIdentityService;
    }

    public async Task<UserDetailsResult?> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        var user = await _userIdentityService.GetUserByIdAsync(request.UserId);
        return user;
    }
}
