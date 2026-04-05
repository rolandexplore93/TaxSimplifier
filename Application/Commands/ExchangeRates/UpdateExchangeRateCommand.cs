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

namespace Application.Commands.ExchangeRates;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.ExchangeRates)]
public class UpdateExchangeRateCommand : IRequest<Unit>
{
    [JsonIgnore]
    public int Id { get; set; }

    [MaxLength(3)]
    public string? CurrencyCode { get; set; }

    public decimal? BuyingRate { get; set; }

    public decimal? CentralRate { get; set; }

    public decimal? SellingRate { get; set; }

    public DateTime? RateDate { get; set; }

    [JsonIgnore]
    public Guid AdminUserId { get; set; }
}

public class UpdateExchangeRateCommandValidator : AbstractValidator<UpdateExchangeRateCommand>
{
    public UpdateExchangeRateCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Exchange rate ID is required");

        RuleFor(x => x.CurrencyCode)
            .Length(3).WithMessage("Currency code must be exactly 3 characters")
            .Matches(@"^[A-Z]+$").WithMessage("Currency code must contain only uppercase letters")
            .When(x => !string.IsNullOrWhiteSpace(x.CurrencyCode));

        RuleFor(x => x.BuyingRate)
            .GreaterThan(0).WithMessage("Buying rate must be greater than 0")
            .When(x => x.BuyingRate.HasValue);

        RuleFor(x => x.CentralRate)
            .GreaterThan(0).WithMessage("Central rate must be greater than 0")
            .When(x => x.CentralRate.HasValue);

        RuleFor(x => x.SellingRate)
            .GreaterThan(0).WithMessage("Selling rate must be greater than 0")
            .When(x => x.SellingRate.HasValue);

        RuleFor(x => x)
            .Must(x => !string.IsNullOrWhiteSpace(x.CurrencyCode) ||
                x.BuyingRate.HasValue ||
                x.CentralRate.HasValue ||
                x.SellingRate.HasValue ||
                x.RateDate.HasValue)
            .WithMessage("At least one field must be provided for update");
    }
}

public class UpdateExchangeRateCommandHandler : IRequestHandler<UpdateExchangeRateCommand, Unit>
{
    private readonly IExchangeRateRepository _exchangeRateRepository;
    private readonly IExchangeRateService _exchangeRateService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public UpdateExchangeRateCommandHandler(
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

    public async Task<Unit> Handle(UpdateExchangeRateCommand request, CancellationToken cancellationToken)
    {
        var exchangeRate = await _exchangeRateRepository.GetByIdAsync(request.Id);
        if (exchangeRate == null)
        {
            throw new DomainException(
                userMessage: UserMessages.ExchangeRateNotFound,
                logMessage: $"Exchange rate {request.Id} not found for update",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }

        var oldCentralRate = exchangeRate.CentralRate;

        if (!string.IsNullOrWhiteSpace(request.CurrencyCode)) exchangeRate.CurrencyCode = request.CurrencyCode.Trim().ToUpperInvariant();
        if (request.BuyingRate.HasValue) exchangeRate.BuyingRate = request.BuyingRate.Value;
        if (request.CentralRate.HasValue) exchangeRate.CentralRate = request.CentralRate.Value;
        if (request.SellingRate.HasValue) exchangeRate.SellingRate = request.SellingRate.Value;
        if (request.RateDate.HasValue) exchangeRate.RateDate = request.RateDate.Value;

        // Validate rate ordering with effective values
        if (exchangeRate.BuyingRate > exchangeRate.CentralRate || exchangeRate.CentralRate > exchangeRate.SellingRate)
        {
            throw new DomainException(
                userMessage: "Rates must follow: Buying Rate <= Central Rate <= Selling Rate",
                logMessage: $"Exchange rate update failed: Invalid rate ordering for {request.Id}",
                errorCode: ErrorCodes.ValidationFailed,
                statusCode: StatusCodes.BadRequest);
        }

        await _exchangeRateRepository.UpdateAsync(exchangeRate);

        _exchangeRateService.InvalidateCache(exchangeRate.CurrencyCode);

        _logger.LogInfo("Exchange rate updated: {CurrencyCode} on {RateDate}, CentralRate changed from {OldRate} to {NewRate}",
            exchangeRate.CurrencyCode, exchangeRate.RateDate, oldCentralRate, exchangeRate.CentralRate);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.EXCHANGE_RATE_UPDATED,
            request.AdminUserId,
            null,
            new List<string> { "Admin" },
            (await _currentUserService.GetCurrentUserContextAsync())?.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Information);

        return Unit.Value;
    }
}
