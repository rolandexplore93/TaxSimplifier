using Application.Common.Logging;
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

namespace Application.Commands.Users;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.TPC)]
public class SendTpcInvitationCommand : IRequest<SendTpcInvitationResult>
{
    [Required]
    [MinLength(1, ErrorMessage = "At least one client info is required")]
    //public List<Guid> ClientUserIds { get; set; } = [];

    public List<TpcInvitationRequest> TpcClients { get; set; } = [];
}

public record TpcInvitationRequest
{
    [Required]
    public Guid ClientUserId { get; set; }
    [Required]
    public string ClientName { get; set; }
}

public class SendTpcInvitationResult
{
    public List<string> Sent { get; set; } = [];
    public List<TpcInvitationFailedItem> Failed { get; set; } = [];
    public string Summary => $"{Sent.Count} invitation(s) sent" +  (Failed.Count > 0 ? $", {Failed.Count} failed." : ".");
}

public record TpcInvitationFailedItem(string ClientName, string Reason);

public class SendTpcInvitationCommandValidator : AbstractValidator<SendTpcInvitationCommand>
{
    public SendTpcInvitationCommandValidator()
    {
        RuleFor(x => x.TpcClients)
            .NotEmpty().WithMessage("At least one client information is required.")
            .Must(clients => clients.Count <= 50).WithMessage("Maximum 50 invitations per request.");
    }
}

public class SendTpcInvitationCommandHandler : IRequestHandler<SendTpcInvitationCommand, SendTpcInvitationResult>
{
    private readonly IUserIdentityService _identityService;
    private readonly ILoggerManager _logger;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public SendTpcInvitationCommandHandler(
        IUserIdentityService identityService,
        ILoggerManager logger,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _identityService = identityService;
        _logger = logger;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<SendTpcInvitationResult> Handle(SendTpcInvitationCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var tpnUserId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "SendTpcInvitation: requester user ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        _logger.LogInfo("SendTpcInvitation: TPN {TpnId} sending invitations to {Count} client(s)", tpnUserId, request.TpcClients.Count);
        var practitioner = await _identityService.GetUserByIdAsync(tpnUserId);
        if (practitioner == null)
        {
            throw new DomainException(
                userMessage: UserMessages.TpnNotFound,
                logMessage: $"SendTpcInvitation: tax practitioner ={tpnUserId} record not found.",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        var practitionerName = $"{practitioner.FirstName} {practitioner.LastName}";
        var result = new SendTpcInvitationResult();

        request.TpcClients = request.TpcClients
            .GroupBy(c => c.ClientUserId)
            .Select(g => g.First())
            .ToList();

        foreach (var client in request.TpcClients)
        {
            try
            {
                await _identityService.SendTpcInvitationAsync(client.ClientUserId, practitionerName);
                result.Sent.Add(client.ClientName);

                _logger.LogInfo("SendTpcInvitation: invitation sent to userId={ClientId}", client.ClientUserId);
            }
            catch (DomainException ex)
            {
                result.Failed.Add(new TpcInvitationFailedItem(client.ClientName, ex.UserMessage));
                _logger.LogWarning("SendTpcInvitation: skipped userId={ClientId} — {Reason}", client.ClientUserId, ex.UserMessage);
            }
            catch (Exception ex)
            {
                result.Failed.Add(new TpcInvitationFailedItem(client.ClientName, "Unexpected error. Please try again."));
                _logger.LogError("SendTpcInvitation: unexpected error for userId={ClientId}", ex, client.ClientUserId);
            }
        }

        _logger.LogInfo("SendTpcInvitation completed: {Sent} sent, {Failed} failed", result.Sent.Count, result.Failed.Count);

        if (result.Sent.Count > 0)
        {
            await _auditService.LogWithPayloadAsync(
                AuditActionTags.TPC_INVITATION_SENT,
                userId: tpnUserId,
                userEmail: userContext.Email,
                userRoles: userContext.Roles?.ToList(),
                requestPayload: new
                {
                    Sent = result.Sent,
                    FailedClientNames = result.Failed.Select(f => f.ClientName)
                },
                severity: AuditSeverity.Information);
        }

        return result;
    }
}
