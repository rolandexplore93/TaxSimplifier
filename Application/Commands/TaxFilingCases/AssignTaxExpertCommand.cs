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
using System.Text.Json.Serialization;

namespace Application.Commands.TaxFilingCases;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.TaxFilingCases)]
public class AssignTaxExpertCommand : IRequest<AssignTaxExpertResult>
{
    [Required(ErrorMessage = "Tax filing case ID is required")]
    public Guid TaxFilingCaseId { get; set; }

    [Required(ErrorMessage = "Assignee user ID is required")]
    public Guid AssigneeUserId { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class AssignTaxExpertResult
{
    public Guid TaxFilingCaseId { get; set; }
    public string InternalReferenceNo { get; set; } = string.Empty;
    public Guid AssignedToUserId { get; set; }
    public string AssignedToName { get; set; } = string.Empty;
    public DateTime AssignedAt { get; set; }
    public bool IsReassignment { get; set; }
}

public class AssignTaxExpertCommandValidator : AbstractValidator<AssignTaxExpertCommand>
{
    public AssignTaxExpertCommandValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty()
            .WithMessage("Tax filing case ID is required");

        RuleFor(x => x.AssigneeUserId)
            .NotEmpty()
            .WithMessage("Assignee user ID is required");
    }
}

public class AssignTaxExpertCommandHandler : IRequestHandler<AssignTaxExpertCommand, AssignTaxExpertResult>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IUserIdentityService _userIdentityService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public AssignTaxExpertCommandHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IUserIdentityService userIdentityService,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _userIdentityService = userIdentityService;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<AssignTaxExpertResult> Handle(
        AssignTaxExpertCommand request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var currentUserId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "AssignTaxExpert: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        // Only TaxExpertLead and Admin can perform this operation.
        var checkRoles = new[] { UserRole.TaxExpertLead.ToString(), UserRole.Admin.ToString() };
        var hasRequiredRole = userContext.Roles?.Any(r => checkRoles.Contains(r)) ?? false;
        if (!hasRequiredRole)
        {
            throw new DomainException(
                userMessage: "Access Denied! You cannot access this resource.",
                logMessage: $"AssignTaxExpert: User {currentUserId} attempted assignment without TEL or Admin role",
                errorCode: ErrorCodes.InsufficientPermissions,
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: "Tax filing case not found",
                logMessage: $"AssignTaxExpert: Tax filing case {request.TaxFilingCaseId} not found",
                errorCode: ErrorCodes.TaxFilingCaseNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        // Validate the assignee exists and has appropriate role
        var assignee = await _userIdentityService.GetUserByIdAsync(request.AssigneeUserId);
        if (assignee == null)
        {
            throw new DomainException(
                userMessage: "Tax Expert account does not exist. Contact our Support for assistance.",
                logMessage: $"AssignTaxExpert: Tax Expert {request.AssigneeUserId} not found",
                errorCode: ErrorCodes.TaxExpertNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        // Verify assignee is either TaxExpert or TaxExpertLead
        var validRoles = new[] { UserRole.TaxExpert.ToString(), UserRole.TaxExpertLead.ToString() };
        var hasValidRole = assignee.Roles?.Any(r => validRoles.Contains(r)) ?? false;
        if (!hasValidRole)
        {
            throw new DomainException(
                userMessage: "You can only assign a tax filing case to a tax expert or tax expert lead.",
                logMessage: $"AssignTaxExpert: User {request.AssigneeUserId} does not have TE or TEL role",
                errorCode: ErrorCodes.InvalidAssigneeRole,
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        var isReassignment = taxFilingCase.AssignedTo.HasValue;
        var previousAssigneeId = taxFilingCase.AssignedTo;

        // Do not reassign to the same user
        if (isReassignment && previousAssigneeId == request.AssigneeUserId)
        {
            throw new DomainException(
                userMessage: "The tax filing case is already assigned to this tax expert.",
                logMessage: $"AssignTaxExpert: Attempted reassignment to same user {request.AssigneeUserId}",
                errorCode: ErrorCodes.TaxFilingCaseAlreadyAssigned,
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        taxFilingCase.AssignedTo = request.AssigneeUserId;
        taxFilingCase.AssignedAt = DateTime.UtcNow;
        taxFilingCase.AssignedBy = currentUserId;
        taxFilingCase.UpdatedAt = DateTime.UtcNow;
        taxFilingCase.LastUpdatedBy = currentUserId;

        await _taxFilingCaseRepository.UpdateAsync(taxFilingCase);

        var currentUser = await _userIdentityService.GetUserByIdAsync(currentUserId);
        await _auditService.LogWithPayloadAsync(
            actionTag: isReassignment ? "TAX_FILING_CASE_REASSIGNED" : "TAX_FILING_CASE_ASSIGNED",
            userId: currentUserId,
            userEmail: currentUser?.Email,
            userRoles: userContext.Roles.ToList(),
            ipAddress: request.IpAddress,
            requestPayload: request,
            severity: AuditSeverity.Information);

        return new AssignTaxExpertResult
        {
            TaxFilingCaseId = taxFilingCase.Id,
            InternalReferenceNo = taxFilingCase.InternalReferenceNo,
            AssignedToUserId = request.AssigneeUserId,
            AssignedToName = $"{assignee.FirstName} {assignee.LastName}".Trim(),
            AssignedAt = taxFilingCase.AssignedAt!.Value,
            IsReassignment = isReassignment
        };
    }
}
