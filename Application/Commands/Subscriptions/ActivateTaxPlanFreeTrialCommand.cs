using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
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
        userMessage: "User not authenticated",
        logMessage: "ActivateTaxPlanFreeTrial: User ID is null",
        errorCode: "AUTH_USER_NOT_FOUND",
        statusCode: StatusCodes.UnauthorizedExceptionCode);

        var fmtClass = await _fmtClassRepository.GetByPackageKeyAsync(request.PackageKey);
        if (fmtClass == null)
        {
            throw new DomainException(
            userMessage: "Invalid pricing plan",
            logMessage: $"FMTClass not found for package key {request.PackageKey}",
            errorCode: "FMT_CLASS_NOT_FOUND",
            statusCode: StatusCodes.NotFoundExceptionCode);
        }

        await EnforceFreeTrialEligibilityAsync(userId, request.TaxYear, request.PackageKey);

        var serviceIntentId = await CreateFreeTrialServiceIntentAsync(userId, request.PackageKey, request.TaxYear);

        var subscription = await _subscriptionService.CreateFreeTrialSubscriptionAsync(
        userId,
        fmtClass.Id,
        request.TaxYear,
        request.TIN,
        serviceIntentId);

        var taxFilingCase = await _taxFilingCaseRepository.GetBySubscriptionIdAsync(subscription.Id);
        if (taxFilingCase == null)
        {
            throw new DomainException(
            userMessage: "Tax filing case creation failed",
            logMessage: $"TaxFilingCase not found for Subscription {subscription.Id}",
            errorCode: "TAX_FILING_CASE_NOT_FOUND",
            statusCode: StatusCodes.InternalServerErrorExceptionCode);
        }

        await _auditService.LogAsync(
        AuditActionTags.SUBSCRIPTION_ACTIVATED,
        userId,
        userContext.Email,
        userContext.Roles,
        request.IpAddress,
        null,
        null,
        $"Free trial activated. PackageKey: {request.PackageKey}, TaxYear: {request.TaxYear}, SubscriptionId: {subscription.Id}",
        AuditSeverity.Information);

        _logger.LogInfo("Free trial activated for user {UserId}. Subscription {SubscriptionId}", userId, subscription.Id);

        return new ActivateTaxPlanFreeTrialResult
        {
            SubscriptionId = subscription.Id,
            TaxFilingCaseId = taxFilingCase.Id
        };
    }

    private async Task EnforceFreeTrialEligibilityAsync(Guid userId, int taxYear, TaxReturnsPackageKey requestedPackageKey)
    {
        var group = GetFreeTrialGroup(requestedPackageKey);

        var subscriptions = await _subscriptionRepository.GetByUserIdAndYearAsync(userId, taxYear);

        var anyFreeTrialInGroup = false;
        foreach (var sub in subscriptions)
        {
            if (sub.PlanType != PlanType.FreeTrial)
            {
                continue;
            }

            var fmtClass = await _fmtClassRepository.GetByIdAsync(sub.FMTClassId);
            if (fmtClass == null)
            {
                continue;
            }

            if (GetFreeTrialGroup(fmtClass.TaxReturnsPackageKey) == group)
            {
                anyFreeTrialInGroup = true;
                break;
            }
        }

        if (anyFreeTrialInGroup)
        {
            throw new DomainException(
            userMessage: "Free trial already used for this tax category and year",
            logMessage: $"User {userId} attempted to activate free trial again for {group} in year {taxYear}",
            errorCode: "FREE_TRIAL_ALREADY_USED",
            statusCode: StatusCodes.BadRequestExceptionCode);
        }
    }

    private string GetFreeTrialGroup(TaxReturnsPackageKey key)
    {
        var k = (int)key;
        if (k >= 1000 && k < 2000) return "PIT_INDIVIDUAL";
        if (k >= 2000 && k < 3000) return "PIT_BUSINESS";
        if (k >= 3000 && k < 6000) return "CIT_COMPANY";
        return "UNKNOWN";
    }

    private async Task<Guid> CreateFreeTrialServiceIntentAsync(Guid userId, TaxReturnsPackageKey packageKey, int taxYear)
    {
        var serviceIntent = new ServiceIntent
        {
            Id = UUID.CreateVersion7(),
            UserId = userId,
            ServiceType = ServiceType.TaxReturns,
            SelectedPackage = (int)packageKey,
            PlanType = PlanType.FreeTrial,
            Status = ServiceIntentStatus.Pending,
            ExpiresAt = new DateTime(taxYear, 12, 31),
            CreatedAt = DateTime.UtcNow
        };

        await _serviceIntentRepository.CreateAsync(serviceIntent);
        return serviceIntent.Id;
    }
}
