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

namespace Application.Commands.FeatureEntitlements;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.FeatureEntitlements)]
public class UpdateFeatureEntitlementLimitBulkCommand : IRequest<UpdateFeatureEntitlementLimitBulkResult>
{
    [Required]
    public FeatureKey FeatureKey { get; set; }

    [Required]
    public PlanType PlanType { get; set; }

    [Required]
    public int NewUsageLimit { get; set; }
}

public class UpdateFeatureEntitlementLimitBulkResult
{
    public int UpdatedCount { get; set; }
}

public class UpdateFeatureEntitlementLimitBulkCommandValidator : AbstractValidator<UpdateFeatureEntitlementLimitBulkCommand>
{
    public UpdateFeatureEntitlementLimitBulkCommandValidator()
    {
        RuleFor(x => x.FeatureKey).IsInEnum().WithMessage("Invalid feature key");
        RuleFor(x => x.PlanType).IsInEnum().WithMessage("Invalid plan type");
        RuleFor(x => x.PlanType).Must(p => p == PlanType.FreeTrial).WithMessage("Bulk entitlement updates are currently only supported for FreeTrial plans");
        RuleFor(x => x.NewUsageLimit).GreaterThanOrEqualTo(0).WithMessage("Usage limit must be zero or greater");
    }
}

public class UpdateFeatureEntitlementLimitBulkCommandHandler : IRequestHandler<UpdateFeatureEntitlementLimitBulkCommand, UpdateFeatureEntitlementLimitBulkResult>
{
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;

    public UpdateFeatureEntitlementLimitBulkCommandHandler(
        IFeatureEntitlementRepository featureEntitlementRepository,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILoggerManager logger)
    {
        _featureEntitlementRepository = featureEntitlementRepository;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<UpdateFeatureEntitlementLimitBulkResult> Handle(UpdateFeatureEntitlementLimitBulkCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "BulkUpdateFeatureEntitlementLimit: User ID is null",
            errorCode: ErrorCodes.AuthUnauthorized,
            statusCode: StatusCodes.Unauthorized);

        var entitlements = await _featureEntitlementRepository.GetByFeatureKeyAndPlanTypeTrackedAsync(
            request.FeatureKey,
            request.PlanType,
            cancellationToken);

        var entitlementList = entitlements.ToList();

        foreach (var entitlement in entitlementList)
        {
            entitlement.UsageLimit = request.NewUsageLimit;
            entitlement.UpdatedAt = DateTime.UtcNow;
        }

        if (entitlementList.Count > 0)
        {
            await _featureEntitlementRepository.UpdateBulkAsync(entitlementList);
            _logger.LogInfo("Bulk updated {Count} entitlements for FeatureKey={FeatureKey}, PlanType={PlanType}, NewLimit={Limit}", entitlementList.Count, request.FeatureKey, request.PlanType, request.NewUsageLimit);
            await _auditService.LogWithPayloadAsync(
                AuditActionTags.FEATURE_ENTITLEMENT_LIMIT_BULK_UPDATED,
                userId,
                userContext?.Email,
                userContext?.Roles,
                userContext?.IpAddress,
                null,
                null,
                request,
                AuditSeverity.Warning);
        }

        return new UpdateFeatureEntitlementLimitBulkResult { UpdatedCount = entitlementList.Count };
    }
}
