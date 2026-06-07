using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Subscriptions;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.TPC)]
public class ActivateTaxPlanCommand : IRequest<Unit>
{
    [Required]
    [JsonIgnore]
    public Guid ClientUserId { get; set; }

    [Required]
    public TaxReturnsPackageKey PackageKey { get; set; }

    [Required]
    [Range(2020, 2100)]
    public int TaxYear { get; set; }

    [MaxLength(200)]
    public string? BusinessName { get; set; }
}

public class ActivateTaxPlanCommandValidator : AbstractValidator<ActivateTaxPlanCommand>
{
    public ActivateTaxPlanCommandValidator()
    {
        RuleFor(x => x.ClientUserId)
            .NotEmpty().WithMessage("Client user ID is required");

        RuleFor(x => x.PackageKey)
            .IsInEnum().WithMessage("Invalid package key");

        RuleFor(x => x.TaxYear)
            .InclusiveBetween(2020, 2100).WithMessage("Tax year must be between 2020 and 2100");

        RuleFor(x => x.BusinessName)
            .NotEmpty().WithMessage("Business name is required for this tax category")
            .When(x => (int)x.PackageKey >= 2000);

        RuleFor(x => x.BusinessName)
            .MaximumLength(200).WithMessage("Business name cannot exceed 200 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.BusinessName));
    }
}

public class ActivateTaxPlanCommandHandler : IRequestHandler<ActivateTaxPlanCommand, Unit>
{
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly IVATRemittanceRepository _vatRemittanceRepository;
    private readonly IUserIdentityService _userIdentityService;
    private readonly IExecutionStrategyTransactionService _transactionService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;

    public ActivateTaxPlanCommandHandler(
        IFMTClassRepository fmtClassRepository,
        IServiceIntentRepository serviceIntentRepository,
        ISubscriptionRepository subscriptionRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IFeatureEntitlementRepository featureEntitlementRepository,
        IVATRemittanceRepository vatRemittanceRepository,
        IUserIdentityService userIdentityService,
        IExecutionStrategyTransactionService transactionService,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILoggerManager logger)
    {
        _fmtClassRepository = fmtClassRepository;
        _serviceIntentRepository = serviceIntentRepository;
        _subscriptionRepository = subscriptionRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _featureEntitlementRepository = featureEntitlementRepository;
        _vatRemittanceRepository = vatRemittanceRepository;
        _userIdentityService = userIdentityService;
        _transactionService = transactionService;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<Unit> Handle(ActivateTaxPlanCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var tpnUserId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "ActivateTaxPlan: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        request.BusinessName = request.BusinessName?.Trim();

        await EnsureClientBelongsToTpnAsync(tpnUserId, request.ClientUserId);

        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync(request.PackageKey);
        if (fmtClass == null)
        {
            throw new DomainException(
                userMessage: UserMessages.InvalidPricingPlan,
                logMessage: $"ActivateTaxPlan: FMTClass not found for package key {request.PackageKey}",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        var categoryGroup = DomainUtil.GetTaxCategoryGroup(request.PackageKey);
        var validationResult = await _taxFilingCaseRepository.ValidateNewTaxPlanAsync(request.ClientUserId, request.TaxYear, request.BusinessName, categoryGroup);
        if (!validationResult.IsValid)
        {
            throw new DomainException(
                userMessage: validationResult.ErrorMessage!,
                logMessage: $"ActivateTaxPlan: Tax plan validation failed for client {request.ClientUserId}",
                errorCode: validationResult.ErrorCode,
                statusCode: StatusCodes.Conflict);
        }

        await _transactionService.ExecuteAsync(async () =>
        {
            var serviceIntent = new ServiceIntent
            {
                Id = UUID.CreateVersion7(),
                UserId = request.ClientUserId,
                ServiceType = ServiceType.TaxReturns,
                SelectedPackage = (int)request.PackageKey,
                PlanType = PlanType.External,
                Status = ServiceIntentStatus.Pending,
                ExpiresAt = null,
                CreatedAt = DateTime.UtcNow,
                BusinessName = request.BusinessName
            };
            await _serviceIntentRepository.CreateAsync(serviceIntent);

            var subscription = new Subscription
            {
                Id = UUID.CreateVersion7(),
                UserId = request.ClientUserId,
                FMTClassId = fmtClass.Id,
                ServiceType = ServiceType.TaxReturns,
                PlanType = PlanType.External,
                SubscriptionStatus = SubscriptionStatus.InActive,
                StartedAt = DateTime.UtcNow,
                EndsAt = new DateTime(request.TaxYear, 12, 31),
                FreeTrialEndsAt = null,
                TaxYear = request.TaxYear,
                CreatedAt = DateTime.UtcNow
            };
            await _subscriptionRepository.CreateAsync(subscription);

            serviceIntent.SubscriptionId = subscription.Id;
            await _serviceIntentRepository.UpdateAsync(serviceIntent);

            var nextRefNo = await _taxFilingCaseRepository.GetNextSequentialNumberForTaxYearAsync(request.TaxYear);
            var internalReferenceNo = DomainUtil.GenerateTaxFilingInternalReferenceNo(request.TaxYear, fmtClass.ClassName, nextRefNo);

            var taxFilingCase = new TaxFilingCase
            {
                Id = UUID.CreateVersion7(),
                InternalReferenceNo = internalReferenceNo,
                SubscriptionId = subscription.Id,
                UserId = request.ClientUserId,
                FMTClassId = fmtClass.Id,
                TaxYear = request.TaxYear,
                TaxFilingStatus = TaxFilingStatus.NotStarted,
                ClearedForTaxFiling = ClearedForTaxFiling.NotCleared,
                IsFromFreeTrial = false,
                BusinessName = request.BusinessName,
                CreatedAt = DateTime.UtcNow,
                AssignedTo = tpnUserId,
                AssignedBy = tpnUserId,
                AssignedAt = DateTime.UtcNow
            };
            taxFilingCase = await _taxFilingCaseRepository.CreateWithUniqueRefNoAsync(taxFilingCase, request.TaxYear);

            await CreateFeatureEntitlementsAsync(subscription.Id, request.ClientUserId, taxFilingCase.Id, request.PackageKey);
            await CreateVATRemittanceRowsAsync(taxFilingCase.Id, request.TaxYear);

            await _auditService.LogWithPayloadAsync(
                AuditActionTags.SUBSCRIPTION_ACTIVATED,
                tpnUserId,
                userContext.Email,
                userContext.Roles,
                userContext.IpAddress,
                null,
                taxFilingCase.Id,
                request,
                AuditSeverity.Information);

            _logger.LogInfo("TPN {TpnUserId}: Activated tax profile for client {ClientUserId}. TaxFilingCase {TaxFilingCaseId}",
                tpnUserId, request.ClientUserId, taxFilingCase.Id);
        }, cancellationToken);

        return Unit.Value;
    }

    private async Task EnsureClientBelongsToTpnAsync(Guid tpnUserId, Guid clientUserId)
    {
        const int pageSize = 100;
        var page = 1;

        while (true)
        {
            var (clients, totalCount) = await _userIdentityService.GetTpcClientsByTpnAsync(tpnUserId, page, pageSize);
            if (clients.Any(c => c.UserId == clientUserId))
                return;

            if (clients.Count == 0 || (page * pageSize) >= totalCount)
                break;

            page++;
        }

        throw new DomainException(
            userMessage: "Client account not found in your record. Please contact support if you think this is an error.",
            logMessage: $"ActivateTaxPlan: client {clientUserId} does not belong to TPN {tpnUserId}",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.NotFound);
    }

    private async Task CreateFeatureEntitlementsAsync(Guid subscriptionId, Guid userId, Guid taxFilingCaseId, TaxReturnsPackageKey packageKey)
    {
        var paidFeatures = PlanFeatureConfiguration.GetFeaturesForPaidPlan(packageKey);
        var entitlements = paidFeatures.Select(feature => new FeatureEntitlement
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            SubscriptionId = subscriptionId,
            TaxFilingCaseId = taxFilingCaseId,
            FeatureKey = feature.FeatureKey,
            IsEnabled = feature.IsEnabled,
            UsageLimit = feature.UsageLimit,
            UsedCount = 0,
            PeriodStarts = DateTime.UtcNow,
            PeriodEnd = null,
            CreatedAt = DateTime.UtcNow
        }).ToList();

        await _featureEntitlementRepository.CreateBulkAsync(entitlements);
        _logger.LogInfo("Created {Count} feature entitlements for Subscription {SubscriptionId}", entitlements.Count, subscriptionId);
    }

    private async Task CreateVATRemittanceRowsAsync(Guid taxFilingCaseId, int taxYear)
    {
        var rows = Enumerable.Range(1, 12)
            .Select(month => new VATRemittance(taxFilingCaseId, taxYear, month))
            .ToList();

        await _vatRemittanceRepository.CreateBulkAsync(rows);
        _logger.LogInfo("Created 12 VAT remittance rows for TaxFilingCase {TaxFilingCaseId}, TaxYear {TaxYear}", taxFilingCaseId, taxYear);
    }
}
