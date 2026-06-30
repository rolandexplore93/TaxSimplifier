using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.TaxReturns;

[Authorize(AuthorizationMethod.Approve, AuthorizationResource.VATRecords)]
public class UpdateVATRemittanceStatusCommand : IRequest<UpdateVATRemittanceStatusResult>
{
    [JsonIgnore]
    public Guid TaxFilingCaseId { get; set; }

    [Required]
    public int TaxYear { get; set; }

    [Required]
    public int VatMonth { get; set; }

    [Required]
    public VATRemittanceStatus Status { get; set; }
}

public class UpdateVATRemittanceStatusResult
{
    public Guid Id { get; set; }
    public int TaxYear { get; set; }
    public int VatMonth { get; set; }
    public string Status { get; set; } = string.Empty;
    public string DisplayStatus { get; set; } = string.Empty;
    public DateTime RemittanceDeadline { get; set; }
    public DateTime FMTProcessingCutOff { get; set; }
}

public class UpdateVATRemittanceStatusCommandValidator : AbstractValidator<UpdateVATRemittanceStatusCommand>
{
    public UpdateVATRemittanceStatusCommandValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty().WithMessage("Tax filing case ID is required");

        RuleFor(x => x.TaxYear)
            .InclusiveBetween(2000, 2100).WithMessage("Tax year must be a valid 4-digit year");

        RuleFor(x => x.VatMonth)
            .InclusiveBetween(1, 12).WithMessage("VAT month must be between 1 and 12");

        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Invalid VAT remittance status value");
    }
}

public class UpdateVATRemittanceStatusCommandHandler : IRequestHandler<UpdateVATRemittanceStatusCommand, UpdateVATRemittanceStatusResult>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IVATRemittanceRepository _vatRemittanceRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public UpdateVATRemittanceStatusCommandHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IVATRemittanceRepository vatRemittanceRepository,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _vatRemittanceRepository = vatRemittanceRepository;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task<UpdateVATRemittanceStatusResult> Handle(UpdateVATRemittanceStatusCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "UpdateVATRemittanceStatus: User ID is null",
            errorCode: ErrorCodes.UnauthorizedAccess,
            statusCode: StatusCodes.Unauthorized);

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: UserMessages.TaxFilingCaseNotFound,
                logMessage: $"User {userId} - UpdateVATRemittanceStatus: TaxFilingCase {request.TaxFilingCaseId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }
        var hasElevatedAccess = DomainUtil.HasAnyRole(userContext.Roles, DomainUtil.GetSet4Roles());
        if (!hasElevatedAccess && taxFilingCase.UserId != userId)
        {
            throw new DomainException(
                userMessage: UserMessages.Forbidden,
                logMessage: $"User {userId} - UpdateVATRemittanceStatus: Attempted to modify TaxFilingCase {request.TaxFilingCaseId} owned by another user",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }

        var remittance = await _vatRemittanceRepository.GetByMonthAsync(request.TaxFilingCaseId, request.TaxYear, request.VatMonth, cancellationToken);
        if (remittance == null)
        {
            throw new DomainException(
                userMessage: "VAT remittance record not found for the specified month.",
                logMessage: $"User {userId} - UpdateVATRemittanceStatus: No remittance row found for TaxFilingCase {request.TaxFilingCaseId}, Year {request.TaxYear}, Month {request.VatMonth}",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        // Fetch tracked for mutation
        var tracked = await _vatRemittanceRepository.FirstOrDefaultTrackedAsync(x => x.Id == remittance.Id);
        tracked!.VATRemittanceStatus = request.Status;
        tracked.LastUpdatedBy = userId;
        tracked.UpdatedAt = DateTime.UtcNow;

        await _vatRemittanceRepository.UpdateAsync(tracked);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.VAT_REMITTANCE_STATUS_UPDATED,
            userId: userId,
            userEmail: userContext.Email,
            userRoles: userContext.Roles?.ToList(),
            ipAddress: userContext.IpAddress,
            taxProfileId: request.TaxFilingCaseId,
            requestPayload: new { request.TaxFilingCaseId, request.TaxYear, request.VatMonth, request.Status },
            severity: AuditSeverity.Information);

        var today = DateTime.UtcNow.Date;
        return new UpdateVATRemittanceStatusResult
        {
            Id = tracked.Id,
            TaxYear = tracked.TaxYear,
            VatMonth = tracked.VatMonth,
            Status = tracked.VATRemittanceStatus.ToString(),
            DisplayStatus = DisplayNameHelper.GetVATRemittanceStatusDisplayName(tracked.VATRemittanceStatus, today, tracked.FMTProcessingCutOff, tracked.WarningThresholdDate),
            RemittanceDeadline = tracked.RemittanceDeadline,
            FMTProcessingCutOff = tracked.FMTProcessingCutOff
        };
    }
}
