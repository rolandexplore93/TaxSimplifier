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
}

public class UpdateExchangeRateCommandValidator : AbstractValidator<UpdateExchangeRateCommand>
{
    public UpdateExchangeRateCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("Exchange rate ID is required");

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

        exchangeRate.BuyingRate = request.BuyingRate;
        exchangeRate.CentralRate = request.CentralRate;
        exchangeRate.SellingRate = request.SellingRate;

        await _exchangeRateRepository.UpdateAsync(exchangeRate);

        _exchangeRateService.InvalidateCache(exchangeRate.CurrencyCode);

        _logger.LogInfo("Exchange rate updated: {CurrencyCode} on {RateDate}, CentralRate changed from {OldRate} to {NewRate}",
            exchangeRate.CurrencyCode, exchangeRate.RateDate, oldCentralRate, request.CentralRate);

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
