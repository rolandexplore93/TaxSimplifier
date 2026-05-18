using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Commands.TaxReturns;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.TaxReturns)]
public class UpdateTaxFilingCaseCommand : IRequest
{
    [JsonIgnore]
    public Guid TaxFilingCaseId { get; set; }

    public VATRegistrationStatus? VATRegistrationStatus { get; set; }
}

public class UpdateTaxFilingCaseCommandValidator : AbstractValidator<UpdateTaxFilingCaseCommand>
{
    public UpdateTaxFilingCaseCommandValidator()
    {
        RuleFor(x => x.TaxFilingCaseId)
            .NotEmpty().WithMessage("Tax filing case ID is required");

        RuleFor(x => x)
            .Must(x => x.VATRegistrationStatus.HasValue)
            .WithMessage("At least one field must be provided for update");

        RuleFor(x => x.VATRegistrationStatus)
            .IsInEnum().WithMessage("Invalid VAT registration status value")
            .When(x => x.VATRegistrationStatus.HasValue);
    }
}

public class UpdateTaxFilingCaseCommandHandler : IRequestHandler<UpdateTaxFilingCaseCommand>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;

    public UpdateTaxFilingCaseCommandHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICurrentUserService currentUserService,
        IAuditService auditService)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _currentUserService = currentUserService;
        _auditService = auditService;
    }

    public async Task Handle(UpdateTaxFilingCaseCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "UpdateTaxFilingCase: User ID is null",
            errorCode: ErrorCodes.UnauthorizedAccess,
            statusCode: StatusCodes.Unauthorized);

        var taxFilingCase = await _taxFilingCaseRepository.FirstOrDefaultTrackedAsync(x => x.Id == request.TaxFilingCaseId, cancellationToken);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: UserMessages.TaxFilingCaseNotFound,
                logMessage: $"User {userId} - UpdateTaxFilingCase: TaxFilingCase {request.TaxFilingCaseId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }
        if (taxFilingCase.UserId != userId)
        {
            throw new DomainException(
                userMessage: UserMessages.Forbidden,
                logMessage: $"User {userId} - UpdateTaxFilingCase: Attempted to update TaxFilingCase {request.TaxFilingCaseId} owned by another user",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }

        if (request.VATRegistrationStatus.HasValue)
            taxFilingCase.VATRegistrationStatus = request.VATRegistrationStatus.Value;

        taxFilingCase.UpdatedAt = DateTime.UtcNow;
        taxFilingCase.LastUpdatedBy = userId;

        await _taxFilingCaseRepository.UpdateAsync(taxFilingCase);
        await _taxFilingCaseRepository.SaveChanges();

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.TAX_FILING_CASE_UPDATED,
            userId: userId,
            userEmail: userContext.Email,
            userRoles: userContext.Roles?.ToList(),
            ipAddress: userContext.IpAddress,
            taxProfileId: request.TaxFilingCaseId,
            requestPayload: new { request.TaxFilingCaseId, request.VATRegistrationStatus },
            severity: AuditSeverity.Information);
    }
}
