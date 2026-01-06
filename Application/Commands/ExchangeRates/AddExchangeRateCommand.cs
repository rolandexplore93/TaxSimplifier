using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.ExchangeRates;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.ExchangeRates)]
public class AddExchangeRateCommand : IRequest<AddExchangeRateResult>
{
    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string CurrencyCode { get; set; } = string.Empty;

    [Required]
    public DateTime RateDate { get; set; }

    [Required]
    [Range(0.000001, double.MaxValue)]
    public decimal BuyingRate { get; set; }

    [Required]
    [Range(0.000001, double.MaxValue)]
    public decimal CentralRate { get; set; }

    [Required]
    [Range(0.000001, double.MaxValue)]
    public decimal SellingRate { get; set; }

    [JsonIgnore]
    public Guid AdminUserId { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class AddExchangeRateResult
{
    public int Id { get; set; }
    public string CurrencyCode { get; set; } = string.Empty;
    public DateTime RateDate { get; set; }
    public decimal BuyingRate { get; set; }
    public decimal CentralRate { get; set; }
    public decimal SellingRate { get; set; }
}

public class AddExchangeRateCommandValidator : AbstractValidator<AddExchangeRateCommand>
{
    public AddExchangeRateCommandValidator()
    {
        RuleFor(x => x.CurrencyCode)
            .NotEmpty().WithMessage("Currency code is required")
            .Length(3).WithMessage("Currency code must be exactly 3 characters")
            .Matches("^[A-Z]{3}$").WithMessage("Currency code must be 3 uppercase letters (e.g., USD, GBP, EUR)");

        RuleFor(x => x.RateDate)
            .NotEmpty().WithMessage("Rate date is required")
            .LessThanOrEqualTo(DateTime.UtcNow.Date).WithMessage("Rate date cannot be in the future");

        RuleFor(x => x.BuyingRate)
            .GreaterThan(0).WithMessage("Buying rate must be greater than 0");

        RuleFor(x => x.CentralRate)
            .GreaterThan(0).WithMessage("Central rate must be greater than 0");

        RuleFor(x => x.SellingRate)
            .GreaterThan(0).WithMessage("Selling rate must be greater than 0");

        RuleFor(x => x)
            .Must(x => x.BuyingRate <= x.CentralRate && x.CentralRate <= x.SellingRate)
            .WithMessage("Rates must follow: Buying Rate <= Central Rate <= Selling Rate");
    }
}

public class AddExchangeRateCommandHandler : IRequestHandler<AddExchangeRateCommand, AddExchangeRateResult>
{
    private readonly IExchangeRateRepository _exchangeRateRepository;
    private readonly IExchangeRateService _exchangeRateService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public AddExchangeRateCommandHandler(
        IExchangeRateRepository exchangeRateRepository,
        IExchangeRateService exchangeRateService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _exchangeRateRepository = exchangeRateRepository;
        _exchangeRateService = exchangeRateService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<AddExchangeRateResult> Handle(AddExchangeRateCommand request, CancellationToken cancellationToken)
    {
        var currencyCode = request.CurrencyCode.ToUpperInvariant();
        var rateDate = request.RateDate.Date;

        var existingRate = await _exchangeRateRepository.RateExistsAsync(currencyCode, rateDate, cancellationToken);
        if (existingRate)
        {
            throw new DomainException(
                userMessage: $"Exchange rate for {currencyCode} on {rateDate:yyyy-MM-dd} already exists",
                logMessage: $"Duplicate exchange rate attempt: {currencyCode} on {rateDate:yyyy-MM-dd}",
                errorCode: "EXCHANGE_RATE_EXISTS",
                statusCode: StatusCodes.ConflictExceptionCode);
        }

        var exchangeRate = new ExchangeRate
        {
            CurrencyCode = currencyCode,
            RateDate = rateDate,
            BuyingRate = request.BuyingRate,
            CentralRate = request.CentralRate,
            SellingRate = request.SellingRate
        };

        var createdRate = await _exchangeRateRepository.CreateAsync(exchangeRate);

        _exchangeRateService.InvalidateCache(currencyCode);

        _logger.LogInfo("Exchange rate added: {CurrencyCode} on {RateDate} with CentralRate {CentralRate}",
            currencyCode, rateDate, request.CentralRate);

        await _auditService.LogAsync(
            AuditActionTags.EXCHANGE_RATE_ADDED,
            request.AdminUserId,
            null,
            new List<string> { "Admin" },
            request.IpAddress,
            null,
            null,
            $"Exchange rate added: {currencyCode} on {rateDate:yyyy-MM-dd}, CentralRate: {request.CentralRate}",
            AuditSeverity.Information);

        return new AddExchangeRateResult
        {
            Id = createdRate.Id,
            CurrencyCode = createdRate.CurrencyCode,
            RateDate = createdRate.RateDate,
            BuyingRate = createdRate.BuyingRate,
            CentralRate = createdRate.CentralRate,
            SellingRate = createdRate.SellingRate
        };
    }
}
