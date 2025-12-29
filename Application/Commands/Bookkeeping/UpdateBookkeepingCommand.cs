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
public class UpdateBookkeepingCommand : IRequest<Unit>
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
    public DateTime TransactionDate { get; set; }

    [MaxLength(100)]
    public string? SourceOfIncome { get; set; }

    [MaxLength(50)]
    public string? CountryOfIncomeSource { get; set; }

    public decimal? ConversionRate { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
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

        RuleFor(x => x.TransactionDate)
            .NotEmpty().WithMessage("Transaction date is required")
            .LessThanOrEqualTo(DateTime.UtcNow).WithMessage("Transaction date cannot be in the future");

        RuleFor(x => x.ConversionRate)
            .GreaterThan(0).WithMessage("Conversion rate must be greater than 0")
            .When(x => x.ConversionRate.HasValue);
    }
}

public class UpdateBookkeepingCommandHandler : IRequestHandler<UpdateBookkeepingCommand, Unit>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public UpdateBookkeepingCommandHandler(
        IBookkeepingRepository bookkeepingRepository,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _bookkeepingRepository = bookkeepingRepository;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<Unit> Handle(UpdateBookkeepingCommand request, CancellationToken cancellationToken)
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

        bookkeeping.Category = request.Category.Trim();
        bookkeeping.Description = request.Description?.Trim();
        bookkeeping.SubtotalAmount = request.SubtotalAmount;
        bookkeeping.VATAmount = request.VATAmount;
        bookkeeping.TotalAmount = request.SubtotalAmount + request.VATAmount;
        bookkeeping.TransactionDate = request.TransactionDate;
        bookkeeping.SourceOfIncome = request.SourceOfIncome?.Trim();
        bookkeeping.CountryOfIncomeSource = request.CountryOfIncomeSource?.Trim();
        bookkeeping.ConversionRate = request.ConversionRate;
        bookkeeping.ModifiedAt = DateTime.UtcNow;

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

        return Unit.Value;
    }
}
