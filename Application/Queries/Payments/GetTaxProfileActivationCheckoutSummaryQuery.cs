using Application.DTOs.Payment;
using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;

namespace Application.Queries.Payments;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TPC)]
public class GetTaxProfileActivationCheckoutSummaryQuery : IRequest<CheckoutSummaryResult>
{
    public List<Guid> TaxProfileIds { get; set; } = [];
}

public class GetTaxProfileActivationCheckoutSummaryQueryValidator : AbstractValidator<GetTaxProfileActivationCheckoutSummaryQuery>
{
    public GetTaxProfileActivationCheckoutSummaryQueryValidator()
    {
        RuleFor(x => x.TaxProfileIds)
            .NotEmpty().WithMessage("At least one tax profile must be selected")
            .Must(ids => ids.Count <= 50).WithMessage("A maximum of 50 tax profiles can be activated at once");

        RuleForEach(x => x.TaxProfileIds)
            .NotEmpty().WithMessage("Tax profile id cannot be empty");
    }
}

public class GetTaxProfileActivationCheckoutSummaryQueryHandler : IRequestHandler<GetTaxProfileActivationCheckoutSummaryQuery, CheckoutSummaryResult>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IPaymentCalculationService _paymentCalculationService;
    private readonly PaymentSettings _paymentSettings;

    public GetTaxProfileActivationCheckoutSummaryQueryHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        ICurrentUserService currentUserService,
        IPaymentCalculationService paymentCalculationService,
        IOptions<PaymentSettings> paymentSettings)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _currentUserService = currentUserService;
        _paymentCalculationService = paymentCalculationService;
        _paymentSettings = paymentSettings.Value;
    }

    public async Task<CheckoutSummaryResult> Handle(GetTaxProfileActivationCheckoutSummaryQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        if (userContext?.UserId == null)
            throw new DomainException(UserMessages.Unauthenticated, "GetTaxProfileActivationCheckoutSummary: UserContext is null", ErrorCodes.UnauthorizedAccess, StatusCodes.Unauthorized);

        var tpnUserId = userContext.UserId.Value;
        var requestedIds = request.TaxProfileIds.Distinct().ToList();
        var fetchedCases = (await _taxFilingCaseRepository.GetByIdsAsync(requestedIds, cancellationToken)).ToList();

        var notEligible = fetchedCases.Where(c => !TaxFilingCaseRules.IsAwaitingActivation(c)).Select(c => c.InternalReferenceNo).ToList();
        if (notEligible.Count > 0)
            throw new DomainException(
                userMessage: $"Only include tax profiles awaiting activation. These tax profiles are not eligible: {string.Join(", ", notEligible)}",
                logMessage: $"TaxProfileActivation: TPN {tpnUserId} requested non-InActive tax profiles: {string.Join(",", notEligible)}",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: StatusCodes.BadRequest);

        var pricePerProfile = _paymentSettings.TaxProfileActivationPrice;
        var subtotal = pricePerProfile * fetchedCases.Count;
        var breakdown = _paymentCalculationService.CalculatePaymentBreakdown(subtotal, 0, _paymentSettings.VATRate);

        return new CheckoutSummaryResult
        {
            PlanTitle = TaxFilingCaseRules.BuildActivationPlanTitle(fetchedCases.Count),
            SubtotalAmount = subtotal,
            DiscountAmount = 0,
            VATAmount = breakdown.VATAmount,
            VATRate = breakdown.VATRate,
            TotalAmount = breakdown.FinalAmount
        };
    }
}