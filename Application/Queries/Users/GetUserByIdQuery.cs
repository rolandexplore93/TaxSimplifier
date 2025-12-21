using Application.Common.Logging;
using Application.Common.Models;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Queries.Users;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.Users)]
public class GetUserByIdQuery : IRequest<UserDto?>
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

public class GetUserByIdQueryHandler : IRequestHandler<GetUserByIdQuery, UserDto?>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ILoggerManager _loggerManager;

    public GetUserByIdQueryHandler(
        IUserIdentityService userIdentityService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _loggerManager = loggerManager;
    }

    public async Task<UserDto?> Handle(GetUserByIdQuery request, CancellationToken cancellationToken)
    {
        _loggerManager.LogInfo("Fetching user details for UserId: {UserId}", request.UserId);

        return await _userIdentityService.GetUserByIdAsync(request.UserId);
    }
}
