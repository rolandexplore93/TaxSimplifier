using Application.Common.Logging;
using Application.Common.Validators;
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
public class CreateTaxPractitionerClientCommand : IRequest<CreateTpcResult>
{
    [Required]
    [MinLength(1, ErrorMessage = "At least one client is required")]
    public List<TpcClientInput> Clients { get; set; } = [];
}

public class TpcClientInput
{
    [Required(ErrorMessage = "First name is required")]
    [MinLength(2, ErrorMessage = "First name must be at least 2 characters")]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Last name is required")]
    [MinLength(2, ErrorMessage = "Last name must be at least 2 characters")]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "Phone number is required")]
    [MaxLength(16)]
    public string PhoneNumber { get; set; } = string.Empty;
}

public class CreateTpcResult
{
    public List<TpcCreatedItem> Created { get; set; } = [];
    public List<TpcFailedItem> Failed { get; set; } = [];
    public string Summary =>
        $"{Created.Count} client(s) created successfully" +
        (Failed.Count > 0 ? $", {Failed.Count} failed." : ".");
}

public record TpcCreatedItem(Guid UserId, string Email, string FirstName, string LastName);
public record TpcFailedItem(string Email, string FirstName, string LastName, string Reason);


public class CreateTaxPractitionerClientCommandValidator : AbstractValidator<CreateTaxPractitionerClientCommand>
{
    public CreateTaxPractitionerClientCommandValidator()
    {
        RuleFor(x => x.Clients)
            .NotEmpty().WithMessage("At least one client is required.")
            .Must(c => c.Count <= 100).WithMessage("Maximum 100 clients per request.");

        RuleForEach(x => x.Clients).SetValidator(new TpcClientInputValidator());
    }
}

public class TpcClientInputValidator : AbstractValidator<TpcClientInput>
{
    public TpcClientInputValidator()
    {
        RuleFor(x => x.FirstName).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(x => x.LastName).NotEmpty().MinimumLength(2).MaximumLength(100);
        RuleFor(x => x.Email).NotEmpty().EmailAddress().MaximumLength(255);
        RuleFor(x => x.PhoneNumber).IsValidE164PhoneNumber();
    }
}

public class CreateTaxPractitionerClientCommandHandler
    : IRequestHandler<CreateTaxPractitionerClientCommand, CreateTpcResult>
{
    private readonly IUserIdentityService _identityService;
    private readonly ILoggerManager _logger;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public CreateTaxPractitionerClientCommandHandler(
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

    public async Task<CreateTpcResult> Handle(
        CreateTaxPractitionerClientCommand request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var tpnUserId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "CreateTPC: requester user ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        _logger.LogInfo("CreateTPC: TPN {TpnId} initiating bulk TPC creation for {Count} client(s)", tpnUserId, request.Clients.Count);
        var result = new CreateTpcResult();

        foreach (var client in request.Clients)
        {
            try
            {
                var userId = await _identityService.CreateTpcUserAsync(client.Email, client.FirstName, client.LastName, client.PhoneNumber, tpnUserId);

                result.Created.Add(new TpcCreatedItem(userId, client.Email, client.FirstName, client.LastName));

                _logger.LogInfo("CreateTPC: client {Email} created successfully (userId={UserId}) by TPN {TpnId}", client.Email, userId, tpnUserId);
            }
            catch (DomainException ex)
            {
                result.Failed.Add(new TpcFailedItem(client.Email, client.FirstName, client.LastName, ex.UserMessage));

                _logger.LogWarning("CreateTPC: client {Email} skipped — {Reason} (TPN={TpnId})", client.Email, ex.UserMessage, tpnUserId);
            }
            catch (Exception ex)
            {
                result.Failed.Add(new TpcFailedItem(client.Email, client.FirstName, client.LastName, "Unexpected error. Please try again."));

                _logger.LogError("CreateTPC: unexpected error for client {Email} (TPN={TpnId})", ex, client.Email, tpnUserId);
            }
        }

        _logger.LogInfo("CreateTPC: bulk operation completed by TPN {TpnId} — {Created} created, {Failed} failed", tpnUserId, result.Created.Count, result.Failed.Count);

        // Audit only if at least one client was created.
        if (result.Created.Count > 0)
        {
            await _auditService.LogWithPayloadAsync(
                AuditActionTags.TPC_CLIENTS_CREATED,
                userId: tpnUserId,
                userEmail: userContext.Email,
                userRoles: userContext.Roles?.ToList(),
                requestPayload: new
                {
                    Created = result.Created.Select(c => new { c.UserId, c.Email }),
                    FailedEmails = result.Failed.Select(f => f.Email)
                },
                severity: AuditSeverity.Information);
        }

        return result;
    }
}
