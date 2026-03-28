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

    [Required]
    [MaxLength(20)]
    public string TIN { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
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

        RuleFor(x => x.TIN)
        .NotEmpty().WithMessage("TIN is required")
        .Matches(@"^[0-9]{8,20}$").WithMessage("TIN must be 8-20 digits");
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
        var userId = userContext?.UserId ?? throw new DomainException(
        userMessage: "Please login to perform this action",
        logMessage: "ActivateTaxPlanFreeTrial: User ID is null",
        errorCode: ErrorCodes.AuthUserNotFound,
        statusCode: StatusCodes.UnauthorizedExceptionCode);

        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync(request.PackageKey);
        if (fmtClass == null)
        {
            throw new DomainException(
            userMessage: "Invalid pricing plan",
            logMessage: $"FMTClass not found for package key {request.PackageKey}",
            errorCode: ErrorCodes.FmtClassNotFound,
            statusCode: StatusCodes.NotFoundExceptionCode);
        }

        await EnforceFreeTrialEligibilityAsync(userId, request.TaxYear, request.PackageKey, request.TIN);
        await CreateFreeTrialServiceIntentAsync(userId, request.PackageKey, request.TaxYear);

        var subscription = await _subscriptionService.CreateFreeTrialSubscriptionAsync(
        userId,
        fmtClass,
        request.TaxYear,
        request.TIN);

        var taxFilingCase = await _taxFilingCaseRepository.GetBySubscriptionIdAsync(subscription.Id);
        if (taxFilingCase == null)
        {
            throw new DomainException(
            userMessage: "Tax filing case creation failed",
            logMessage: $"TaxFilingCase not found for Subscription {subscription.Id}",
            errorCode: ErrorCodes.TaxFilingCaseNotFound,
            statusCode: StatusCodes.InternalServerErrorExceptionCode);
        }

        await _auditService.LogWithPayloadAsync(
        AuditActionTags.SUBSCRIPTION_ACTIVATED,
        userId,
        userContext.Email,
        userContext.Roles,
        request.IpAddress,
        null,
        taxFilingCase.Id,
        request,
        AuditSeverity.Information);

        _logger.LogInfo("Free trial Tax plan activated for user {UserId}. TaxFilingCase {TaxFilingCaseId}", userId, taxFilingCase.Id);

        return new ActivateTaxPlanFreeTrialResult
        {
            SubscriptionId = subscription.Id,
            TaxFilingCaseId = taxFilingCase.Id
        };
    }

    private async Task EnforceFreeTrialEligibilityAsync(Guid userId, int taxYear, TaxReturnsPackageKey requestedPackageKey, string tin)
    {
        // Check if a tax plan already exists for this TIN and tax year (prevents duplicates)
        //var existingTaxPlan = await _taxFilingCaseRepository.HasTaxPlanForTinAsync(userId, taxYear, tin);
        //if (existingTaxPlan)
        //{
        //    throw new DomainException(
        //        userMessage: "You already have a tax plan for this TIN and tax year",
        //        logMessage: $"User {userId} attempted to create duplicate tax plan for TIN {tin} in {taxYear}",
        //        errorCode: "TAX_PLAN_FOR_TIN_EXISTS",
        //        statusCode: StatusCodes.ConflictExceptionCode);
        //}

        // Check if user already has a tax plan in this category (max 1 free trial per category per year)
        var categoryGroup = DomainUtil.GetTaxCategoryGroup(requestedPackageKey);
        var hasExistingInCategory = await _taxFilingCaseRepository.HasTaxPlanInCategoryAsync(userId, taxYear, categoryGroup);
        if (hasExistingInCategory)
        {
            throw new DomainException(
                userMessage: $"You already have a tax plan in this category for tax year {taxYear}",
                logMessage: $"User {userId} attempted to create duplicate tax plan in category {categoryGroup} for {taxYear}",
                errorCode: ErrorCodes.TaxPlanInCategoryExists,
                statusCode: StatusCodes.ConflictExceptionCode);
        }
    }

    private async Task CreateFreeTrialServiceIntentAsync(Guid userId, TaxReturnsPackageKey packageKey, int taxYear)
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
            CreatedAt = DateTime.UtcNow
        };
        await _serviceIntentRepository.CreateAsync(serviceIntent);
    }
}
