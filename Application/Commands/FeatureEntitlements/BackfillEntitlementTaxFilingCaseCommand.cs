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

namespace Application.Commands.FeatureEntitlements;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.FeatureEntitlements)]
public class BackfillEntitlementTaxFilingCaseCommand : IRequest<BackfillEntitlementTaxFilingCaseResult>
{
}

public class BackfillEntitlementTaxFilingCaseResult
{
    public int UpdatedCount { get; set; }
    public int SkippedCount { get; set; }
}

public class BackfillEntitlementTaxFilingCaseCommandHandler : IRequestHandler<BackfillEntitlementTaxFilingCaseCommand, BackfillEntitlementTaxFilingCaseResult>
{
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;

    public BackfillEntitlementTaxFilingCaseCommandHandler(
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

    public async Task<BackfillEntitlementTaxFilingCaseResult> Handle(
        BackfillEntitlementTaxFilingCaseCommand request,
        CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "BackfillEntitlementTaxFilingCase: User ID is null",
            errorCode: ErrorCodes.AuthUnauthorized,
            statusCode: StatusCodes.Unauthorized);

        var entitlements = await _featureEntitlementRepository.FindTrackedAsync(e => e.TaxFilingCaseId == null, cancellationToken);
        var entitlementList = entitlements.ToList();
        var updatedCount = 0;
        var skippedCount = 0;

        foreach (var entitlement in entitlementList)
        {
            var taxFilingCase = await _taxFilingCaseRepository.GetBySubscriptionIdAsync(entitlement.SubscriptionId);
            if (taxFilingCase != null)
            {
                entitlement.TaxFilingCaseId = taxFilingCase.Id;
                entitlement.UpdatedAt = DateTime.UtcNow;
                updatedCount++;
            }
            else
            {
                skippedCount++;
                _logger.LogWarning("Backfill skipped: No TaxFilingCase found for SubscriptionId={SubscriptionId}, EntitlementId={EntitlementId}", entitlement.SubscriptionId, entitlement.Id);
            }
        }

        if (updatedCount > 0)
        {
            await _featureEntitlementRepository.UpdateBulkAsync(entitlementList.Where(e => e.TaxFilingCaseId != null));
        }

        _logger.LogInfo("Backfill completed: {Updated} updated, {Skipped} skipped", updatedCount, skippedCount);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.FEATURE_ENTITLEMENT_BACKFILL_COMPLETED,
            userId,
            userContext?.Email,
            userContext?.Roles,
            userContext?.IpAddress,
            null,
            null,
            null,
            AuditSeverity.Warning);

        return new BackfillEntitlementTaxFilingCaseResult
        {
            UpdatedCount = updatedCount,
            SkippedCount = skippedCount
        };
    }
}
