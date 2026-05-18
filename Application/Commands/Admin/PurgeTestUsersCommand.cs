using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Commands.Admin;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.Admin)]
public class PurgeTestUsersCommand : IRequest<PurgeTestUsersResult>
{
    [Required, MinLength(1)]
    public List<string> Emails { get; set; } = new();
}

public class PurgeTestUsersResult
{
    public List<string> Purged { get; set; } = new();
    public List<string> NotFound { get; set; } = new();
}

public class PurgeTestUsersCommandHandler : IRequestHandler<PurgeTestUsersCommand, PurgeTestUsersResult>
{
    private readonly ITestDataCleanupService _cleanupService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public PurgeTestUsersCommandHandler(
        ITestDataCleanupService cleanupService,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _cleanupService = cleanupService;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<PurgeTestUsersResult> Handle(PurgeTestUsersCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var result = new PurgeTestUsersResult();

        foreach (var email in request.Emails.Select(e => e.Trim().ToLowerInvariant()).Distinct())
        {
            var outcome = await _cleanupService.PurgeUserByEmailAsync(email);
            if (outcome == null)
                result.NotFound.Add(email);
            else
                result.Purged.Add(email);
        }

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.TEST_USERS_PURGED,
            userId: userContext?.UserId ?? Guid.Empty,
            userEmail: userContext?.Email,
            userRoles: userContext?.Roles?.ToList(),
            ipAddress: userContext?.IpAddress,
            requestPayload: new { Purged = result.Purged, NotFound = result.NotFound },
            severity: AuditSeverity.Warning);

        return result;
    }
}
