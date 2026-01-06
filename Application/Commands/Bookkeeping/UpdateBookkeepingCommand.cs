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

namespace Application.Commands.Bookkeeping;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.TaxReturns)]
public class UpdateBookkeepingCommand : IRequest<UpdateBookkeepingResult>
{
    [JsonIgnore]
    public Guid Id { get; set; }

    [Required]
    [MaxLength(50)]
    public string Category { get; set; }

    [MaxLength(500)]
    public string? Description { get; set; }

    [Required]
    [Range(0, double.MaxValue)]
    public decimal SubtotalAmount { get; set; }

    [Range(0, double.MaxValue)]
    public decimal VATAmount { get; set; }

    [Required]
    [StringLength(3, MinimumLength = 3)]
    public string Currency { get; set; } = "NGN";

    [Required]
    public DateTime TransactionDate { get; set; }

    [MaxLength(100)]
    public string? SourceOfIncome { get; set; }

    [MaxLength(50)]
    public string? CountryOfIncomeSource { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class UpdateBookkeepingResult
{
    public Guid Id { get; set; }
    public string Currency { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal VATAmount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal? ConversionRate { get; set; }
    public decimal? SubtotalAmountNaira { get; set; }
    public decimal? VATAmountNaira { get; set; }
    public decimal? TotalAmountNaira { get; set; }
    public DateTime ModifiedAt { get; set; }
}

public class UpdateBookkeepingCommandValidator : AbstractValidator<UpdateBookkeepingCommand>
{
    public UpdateBookkeepingCommandValidator()
    {
        RuleFor(x => x.Id)
            .NotEmpty().WithMessage("Bookkeeping ID is required");

        RuleFor(x => x.Category)
            .NotEmpty().WithMessage("Category is required")
            .MaximumLength(50);

        RuleFor(x => x.Description)
            .MaximumLength(500);

        RuleFor(x => x.SubtotalAmount)
            .GreaterThanOrEqualTo(0).WithMessage("Subtotal amount must be greater than or equal to 0");

        RuleFor(x => x.VATAmount)
            .GreaterThanOrEqualTo(0).WithMessage("VAT amount must be greater than or equal to 0");

        RuleFor(x => x.Currency)
            .NotEmpty().WithMessage("Currency is required")
            .Length(3).WithMessage("Currency code must be exactly 3 characters")
            .Matches("^[A-Za-z]{3}$").WithMessage("Currency code must be 3 letters (e.g., NGN, USD, GBP)");

        RuleFor(x => x.TransactionDate)
            .NotEmpty().WithMessage("Transaction date is required")
            .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Transaction date cannot be in the future");
    }
}

public class UpdateBookkeepingCommandHandler : IRequestHandler<UpdateBookkeepingCommand, UpdateBookkeepingResult>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly IExchangeRateService _exchangeRateService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public UpdateBookkeepingCommandHandler(
        IBookkeepingRepository bookkeepingRepository,
        IExchangeRateService exchangeRateService,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _bookkeepingRepository = bookkeepingRepository;
        _exchangeRateService = exchangeRateService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<UpdateBookkeepingResult> Handle(UpdateBookkeepingCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "UpdateBookkeeping: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var bookkeeping = await _bookkeepingRepository.GetByIdAsync(request.Id);
        if (bookkeeping == null)
        {
            throw new DomainException(
                userMessage: "Bookkeeping record not found",
                logMessage: $"Bookkeeping {request.Id} not found",
                errorCode: "BOOKKEEPING_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (bookkeeping.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to bookkeeping record",
                logMessage: $"User {userId} attempted to update Bookkeeping {request.Id}",
                errorCode: "UNAUTHORIZED_ACCESS",
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        var totalAmount = request.SubtotalAmount + request.VATAmount;
        var currencyCode = request.Currency.ToUpperInvariant();

        bookkeeping.Category = request.Category.Trim();
        bookkeeping.Description = request.Description?.Trim();
        bookkeeping.SubtotalAmount = request.SubtotalAmount;
        bookkeeping.VATAmount = request.VATAmount;
        bookkeeping.TotalAmount = totalAmount;
        bookkeeping.Currency = currencyCode;
        bookkeeping.TransactionDate = request.TransactionDate;
        bookkeeping.SourceOfIncome = request.SourceOfIncome?.Trim();
        bookkeeping.CountryOfIncomeSource = request.CountryOfIncomeSource?.Trim();
        bookkeeping.ModifiedAt = DateTime.UtcNow;

        if (currencyCode != "NGN")
        {
            var rate = await _exchangeRateService.GetApplicableRateAsync(currencyCode, request.TransactionDate, cancellationToken);

            if (rate == null)
            {
                throw new DomainException(
                    userMessage: $"CBN exchange rate for {currencyCode} is not available. Please contact support or try again later.",
                    logMessage: $"Exchange rate not found for {currencyCode} on {request.TransactionDate:yyyy-MM-dd}",
                    errorCode: "EXCHANGE_RATE_NOT_FOUND",
                    statusCode: StatusCodes.UnprocessableEntityExceptionCode);
            }

            bookkeeping.ConversionRate = rate.CentralRate;
            bookkeeping.SubtotalAmountNaira = request.SubtotalAmount * rate.CentralRate;
            bookkeeping.VATAmountNaira = request.VATAmount * rate.CentralRate;
            bookkeeping.TotalAmountNaira = totalAmount * rate.CentralRate;

            _logger.LogInfo("Applied CBN rate {CentralRate} for {Currency} on {Date} (rate date: {RateDate})",
                rate.CentralRate, currencyCode, request.TransactionDate, rate.RateDate);
        }
        else
        {
            bookkeeping.ConversionRate = 1;
            bookkeeping.SubtotalAmountNaira = request.SubtotalAmount;
            bookkeeping.VATAmountNaira = request.VATAmount;
            bookkeeping.TotalAmountNaira = totalAmount;
        }

        await _bookkeepingRepository.UpdateAsync(bookkeeping);

        _logger.LogInfo("Bookkeeping record updated: {Id}", request.Id);

        await _auditService.LogAsync(
            bookkeeping.BookkeepingType == BookkeepingType.Inflow ? AuditActionTags.INCOME_BOOKKEEPING_UPDATED : AuditActionTags.EXPENSE_BOOKKEEPING_UPDATED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            $"Bookkeeping record updated: {request.Id}",
            AuditSeverity.Information);

        return new UpdateBookkeepingResult
        {
            Id = bookkeeping.Id,
            Currency = bookkeeping.Currency,
            SubtotalAmount = bookkeeping.SubtotalAmount,
            VATAmount = bookkeeping.VATAmount,
            TotalAmount = bookkeeping.TotalAmount,
            ConversionRate = bookkeeping.ConversionRate,
            SubtotalAmountNaira = bookkeeping.SubtotalAmountNaira,
            VATAmountNaira = bookkeeping.VATAmountNaira,
            TotalAmountNaira = bookkeeping.TotalAmountNaira,
            ModifiedAt = bookkeeping.ModifiedAt ?? DateTime.UtcNow
        };
    }
}
