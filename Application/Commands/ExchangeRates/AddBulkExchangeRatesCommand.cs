using Application.Common.Logging;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Commands.ExchangeRates;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.ExchangeRates)]
public class AddBulkExchangeRatesCommand : IRequest<AddBulkExchangeRatesResult>
{
    public List<AddExchangeRateCommand> Rates { get; set; } = new();

    [JsonIgnore]
    public Guid? UserId { get; set; }

    [JsonIgnore]
    public List<string>? Roles { get; set; } = new();
}

public class AddBulkExchangeRatesResult
{
    public int TotalSubmitted { get; set; }
    public int TotalInserted { get; set; }
    public int TotalSkipped { get; set; }
    public List<BulkExchangeRateItemResult> Results { get; set; } = new();
}

public class BulkExchangeRateItemResult
{
    public string CurrencyCode { get; set; } = string.Empty;
    public DateTime RateDate { get; set; }
    public decimal BuyingRate { get; set; }
    public decimal CentralRate { get; set; }
    public decimal SellingRate { get; set; }
}

public class AddBulkExchangeRatesCommandValidator : AbstractValidator<AddBulkExchangeRatesCommand>
{
    public AddBulkExchangeRatesCommandValidator()
    {
        RuleFor(x => x.Rates)
            .NotEmpty().WithMessage("At least one exchange rate is required")
            .Must(rates => rates.Count <= 100).WithMessage("Maximum 100 rates can be uploaded at once");

        RuleForEach(x => x.Rates).SetValidator(new AddExchangeRateCommandValidator());
    }
}

public class AddBulkExchangeRatesCommandHandler : IRequestHandler<AddBulkExchangeRatesCommand, AddBulkExchangeRatesResult>
{
    private readonly IExchangeRateRepository _exchangeRateRepository;
    private readonly IExchangeRateService _exchangeRateService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public AddBulkExchangeRatesCommandHandler(
        IExchangeRateRepository exchangeRateRepository,
        IExchangeRateService exchangeRateService,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _exchangeRateRepository = exchangeRateRepository;
        _exchangeRateService = exchangeRateService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<AddBulkExchangeRatesResult> Handle(
        AddBulkExchangeRatesCommand request,
        CancellationToken cancellationToken)
    {
        var result = new AddBulkExchangeRatesResult
        {
            TotalSubmitted = request.Rates.Count
        };

        var exchangeRatesToInsert = new List<ExchangeRate>();

        _logger.LogInfo("Starting bulk exchange rate upload: {Count} rates", request.Rates.Count);

        foreach (var rateItem in request.Rates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var currencyCode = rateItem.CurrencyCode.ToUpperInvariant();
            var rateDate = rateItem.RateDate.Date;

            var exists = await _exchangeRateRepository.RateExistsAsync(currencyCode, rateDate, cancellationToken);
            if (exists)
            {
                result.TotalSkipped++;
                continue;
            }

            exchangeRatesToInsert.Add(new ExchangeRate
            {
                CurrencyCode = currencyCode,
                RateDate = rateDate,
                BuyingRate = rateItem.BuyingRate,
                CentralRate = rateItem.CentralRate,
                SellingRate = rateItem.SellingRate
            });
        }
        
        if (exchangeRatesToInsert.Any())
        {
            var insertedExchangeRates = await _exchangeRateRepository.CreateBulkAsync(exchangeRatesToInsert);
            result.TotalInserted = exchangeRatesToInsert.Count;

            foreach (var exchRate in insertedExchangeRates)
            {
                result.Results.Add(new BulkExchangeRateItemResult
                {
                    CurrencyCode = exchRate.CurrencyCode,
                    RateDate = exchRate.RateDate,
                    BuyingRate = exchRate.BuyingRate,
                    CentralRate = exchRate.CentralRate,
                    SellingRate = exchRate.SellingRate
                });
            }

            await _auditService.LogWithPayloadAsync(
            AuditActionTags.EXCHANGE_RATES_BULK_ADDED,
            request.UserId,
            null,
            request.Roles,
            (await _currentUserService.GetCurrentUserContextAsync())?.IpAddress,
            null,
            null,
            exchangeRatesToInsert,
            AuditSeverity.Information);

            _logger.LogInfo("Bulk exchange rate upload completed: {TotalSubmitted} submitted / {TotalInserted} inserted / {TotalSkipped} skipped",
                result.TotalSubmitted, result.TotalInserted, result.TotalSkipped);
        }

        return result;
    }
}
