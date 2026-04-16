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
using System.Text.Json.Serialization;

namespace Application.Commands.FeatureEntitlements;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.FeatureEntitlements)]
public class UpdateTaxProfileFeatureEntitlementCommand : IRequest<Unit>
{
    [JsonIgnore]
    public Guid TaxFilingCaseId { get; set; }

    [Required]
    public FeatureKey FeatureKey { get; set; }

    [Required]
    public int NewUsageLimit { get; set; }
}

public class UpdateTaxProfileFeatureEntitlementCommandValidator : AbstractValidator<UpdateTaxProfileFeatureEntitlementCommand>
{
    public UpdateTaxProfileFeatureEntitlementCommandValidator()
    {
        RuleFor(x => x.TaxFilingCaseId).NotEmpty().WithMessage("Tax filing case ID is required");
        RuleFor(x => x.FeatureKey).IsInEnum().WithMessage("Invalid feature key");
        RuleFor(x => x.NewUsageLimit).GreaterThanOrEqualTo(0).WithMessage("Usage limit must be zero or greater");
    }
}

public class UpdateTaxProfileFeatureEntitlementCommandHandler : IRequestHandler<UpdateTaxProfileFeatureEntitlementCommand, Unit>
{
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;

    public UpdateTaxProfileFeatureEntitlementCommandHandler(
        IFeatureEntitlementRepository featureEntitlementRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILoggerManager logger)
    {
        _featureEntitlementRepository = featureEntitlementRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<Unit> Handle(UpdateTaxProfileFeatureEntitlementCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "UpdateTaxProfileFeatureEntitlement: User ID is null",
            errorCode: ErrorCodes.AuthUnauthorized,
            statusCode: StatusCodes.Unauthorized);

        var taxFilingCase = await _taxFilingCaseRepository.GetByIdAsync(request.TaxFilingCaseId);
        if (taxFilingCase == null)
        {
            throw new DomainException(
                userMessage: UserMessages.TaxFilingCaseNotFound,
                logMessage: $"Tax filing case not found for TaxFilingCaseId={request.TaxFilingCaseId} when updating feature entitlement",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        var entitlement = await _featureEntitlementRepository.GetByTaxFilingCaseAndFeatureTrackedAsync(request.TaxFilingCaseId, request.FeatureKey, cancellationToken);
        if (entitlement == null)
        {
            throw new DomainException(
                userMessage: "Feature entitlement not found for the specified tax profile and feature",
                logMessage: $"Feature entitlement not found for TaxFilingCaseId={request.TaxFilingCaseId}, FeatureKey={request.FeatureKey}",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        entitlement.UsageLimit = request.NewUsageLimit;
        entitlement.UpdatedAt = DateTime.UtcNow;
        await _featureEntitlementRepository.UpdateAsync(entitlement);

        _logger.LogInfo("Updated entitlement for TaxFilingCase={TaxFilingCaseId}, FeatureKey={FeatureKey}, NewLimit={Limit}", request.TaxFilingCaseId, request.FeatureKey, request.NewUsageLimit);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.FEATURE_ENTITLEMENT_LIMIT_UPDATED,
            userId,
            userContext?.Email,
            userContext?.Roles,
            userContext?.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Warning);

        return Unit.Value;
    }
}
