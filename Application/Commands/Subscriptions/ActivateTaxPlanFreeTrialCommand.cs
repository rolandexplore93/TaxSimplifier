using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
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

[Authorize(AuthorizationMethod.Write, AuthorizationResource.TaxReturns)]
public class ActivateTaxPlanFreeTrialCommand : IRequest<ActivateTaxPlanFreeTrialResult>
{
    [Required]
    public TaxReturnsPackageKey PackageKey { get; set; }

    [Required]
    [Range(2020, 2100)]
    public int TaxYear { get; set; }

    /// <summary>
    /// Business or company name — required for PIT_Business/CIT_Company packages.
    /// </summary>
    [MaxLength(200)]
    public string? BusinessName { get; set; }
}

public class ActivateTaxPlanFreeTrialResult
{
    public Guid SubscriptionId { get; set; }
    public Guid TaxFilingCaseId { get; set; }
}

public class ActivateTaxPlanFreeTrialCommandValidator : AbstractValidator<ActivateTaxPlanFreeTrialCommand>
{
    public ActivateTaxPlanFreeTrialCommandValidator()
    {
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

public class ActivateTaxPlanFreeTrialCommandHandler : IRequestHandler<ActivateTaxPlanFreeTrialCommand, ActivateTaxPlanFreeTrialResult>
{
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IServiceIntentRepository _serviceIntentRepository;
    private readonly ISubscriptionService _subscriptionService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;

    public ActivateTaxPlanFreeTrialCommandHandler(
        ISubscriptionRepository subscriptionRepository,
        IFMTClassRepository fmtClassRepository,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IServiceIntentRepository serviceIntentRepository,
        ISubscriptionService subscriptionService,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILoggerManager logger)
    {
        _subscriptionRepository = subscriptionRepository;
        _fmtClassRepository = fmtClassRepository;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _serviceIntentRepository = serviceIntentRepository;
        _subscriptionService = subscriptionService;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
    }

    public async Task<ActivateTaxPlanFreeTrialResult> Handle(ActivateTaxPlanFreeTrialCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        request.BusinessName = request.BusinessName?.Trim();

        var userId = userContext?.UserId ?? throw new DomainException(
        userMessage: UserMessages.Unauthenticated,
        logMessage: "ActivateTaxPlanFreeTrial: User ID is null",
        errorCode: ErrorCodes.ResourceNotFound,
        statusCode: StatusCodes.Unauthorized);

        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync(request.PackageKey);
        if (fmtClass == null)
        {
            throw new DomainException(
            userMessage: UserMessages.InvalidPricingPlan,
            logMessage: $"FMTClass not found for package key {request.PackageKey}",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.NotFound);
        }

        await EnforceFreeTrialEligibilityAsync(userId, request.PackageKey);

        // Enforce duplicate tax plan rules (same validation the paid flow uses)
        var categoryGroup = DomainUtil.GetTaxCategoryGroup(request.PackageKey);
        var validationResult = await _taxFilingCaseRepository.ValidateNewTaxPlanAsync(userId, request.TaxYear, request.BusinessName, categoryGroup);
        if (!validationResult.IsValid)
        {
            throw new DomainException(
                userMessage: validationResult.ErrorMessage!,
                logMessage: $"ActivateTaxPlanFreeTrial: Tax plan validation failed for user {userId}",
                errorCode: validationResult.ErrorCode,
                statusCode: StatusCodes.Conflict);
        }

        await CreateFreeTrialServiceIntentAsync(userId, request.PackageKey, request.TaxYear, request.BusinessName);

        var subscription = await _subscriptionService.CreateFreeTrialSubscriptionAsync(userId, fmtClass, request.TaxYear, request.BusinessName);

        var taxFilingCase = await _taxFilingCaseRepository.GetBySubscriptionIdAsync(subscription.Id);
        if (taxFilingCase == null)
        {
            throw new DomainException(
            userMessage: "Tax filing case creation failed",
            logMessage: $"TaxFilingCase not found for Subscription {subscription.Id}",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.InternalServerError);
        }

        await _auditService.LogWithPayloadAsync(
        AuditActionTags.SUBSCRIPTION_ACTIVATED,
        userId,
        userContext.Email,
        userContext.Roles,
        userContext.IpAddress,
        null,
        taxFilingCase.Id,
        request,
        AuditSeverity.Information);

        _logger.LogInfo("User {UserId}: Free trial Tax plan activated. TaxFilingCase {TaxFilingCaseId}", userId, taxFilingCase.Id);

        return new ActivateTaxPlanFreeTrialResult
        {
            SubscriptionId = subscription.Id,
            TaxFilingCaseId = taxFilingCase.Id
        };
    }

    private async Task EnforceFreeTrialEligibilityAsync(Guid userId, TaxReturnsPackageKey requestedPackageKey)
    {
        // Check if user has ever used a free trial in this category (one free trial per category, ever)
        var categoryGroup = DomainUtil.GetTaxCategoryGroup(requestedPackageKey);
        var hasUsedFreeTrial = await _taxFilingCaseRepository.HasFreeTrialInCategoryAsync(userId, categoryGroup);
        if (hasUsedFreeTrial)
        {
            throw new DomainException(
                userMessage: $"You have already used your free trial for this tax category",
                logMessage: $"User {userId} attempted to use free trial again in category {categoryGroup}",
                errorCode: ErrorCodes.FreeTrialAlreadyUsed,
                statusCode: StatusCodes.Conflict);
        }
    }

    private async Task CreateFreeTrialServiceIntentAsync(Guid userId, TaxReturnsPackageKey packageKey, int taxYear, string? businessName)
    {
        var serviceIntent = new ServiceIntent
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            ServiceType = ServiceType.TaxReturns,
            SelectedPackage = (int)packageKey,
            PlanType = PlanType.FreeTrial,
            Status = ServiceIntentStatus.FreeTrialStarted,
            ExpiresAt = null,
            CreatedAt = DateTime.UtcNow,
            BusinessName = businessName
        };
        await _serviceIntentRepository.CreateAsync(serviceIntent);
    }
}
