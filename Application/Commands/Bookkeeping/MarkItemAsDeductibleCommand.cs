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
using System.Text.Json.Serialization;

namespace Application.Commands.Bookkeeping;

[Authorize(AuthorizationMethod.Update, AuthorizationResource.TaxReturns)]
public class MarkItemAsDeductibleCommand : IRequest<MarkItemAsDeductibleResult>
{
    [JsonIgnore]
    public Guid BookkeepingItemId { get; set; }

    public bool IsDeductible { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class MarkItemAsDeductibleResult
{
    public Guid BookkeepingItemId { get; set; }
    public string ItemName { get; set; } = string.Empty;
    public bool IsDeductible { get; set; }
    public Guid BookkeepingId { get; set; }
    public bool HasDeductibleItems { get; set; }
}

public class MarkItemAsDeductibleCommandValidator : AbstractValidator<MarkItemAsDeductibleCommand>
{
    public MarkItemAsDeductibleCommandValidator()
    {
        RuleFor(x => x.BookkeepingItemId)
            .NotEmpty().WithMessage("Bookkeeping item ID is required");
    }
}

public class MarkItemAsDeductibleCommandHandler : IRequestHandler<MarkItemAsDeductibleCommand, MarkItemAsDeductibleResult>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly IBookkeepingItemRepository _bookkeepingItemRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public MarkItemAsDeductibleCommandHandler(
        IBookkeepingRepository bookkeepingRepository,
        IBookkeepingItemRepository bookkeepingItemRepository,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _bookkeepingRepository = bookkeepingRepository;
        _bookkeepingItemRepository = bookkeepingItemRepository;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<MarkItemAsDeductibleResult> Handle(MarkItemAsDeductibleCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "MarkItemAsDeductible: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var allowedRoles = new[] { "Admin", "TaxExpertLead", "TaxExpert" };
        if (!userContext.Roles.Any(r => allowedRoles.Contains(r)))
        {
            throw new DomainException(
                userMessage: "You do not have permission to do this. Please contact support.",
                logMessage: $"User {userId} with roles [{string.Join(", ", userContext.Roles)}] attempted to mark item as deductible",
                errorCode: ErrorCodes.InsufficientPermissions,
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        var bookkeepingItem = await _bookkeepingItemRepository.GetByIdAsync(request.BookkeepingItemId);
        if (bookkeepingItem == null)
        {
            throw new DomainException(
                userMessage: "Bookkeeping item not found",
                logMessage: $"BookkeepingItem {request.BookkeepingItemId} not found",
                errorCode: ErrorCodes.BookkeepingItemNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        var bookkeeping = await _bookkeepingRepository.GetByIdAsync(bookkeepingItem.BookkeepingId);
        if (bookkeeping == null)
        {
            throw new DomainException(
                userMessage: "Bookkeeping record not found",
                logMessage: $"Bookkeeping {bookkeepingItem.BookkeepingId} not found for item {request.BookkeepingItemId}",
                errorCode: ErrorCodes.BookkeepingNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        // Only expense items can be marked as deductible
        if (bookkeeping.BookkeepingType != BookkeepingType.Expense)
        {
            throw new DomainException(
                userMessage: "Only expense items can be marked as deductible",
                logMessage: $"Attempted to mark item in {bookkeeping.BookkeepingType} record as deductible",
                errorCode: ErrorCodes.InvalidOperation,
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        bookkeepingItem.IsDeductible = request.IsDeductible;
        bookkeepingItem.ModifiedAt = DateTime.UtcNow;
        await _bookkeepingItemRepository.UpdateAsync(bookkeepingItem);

        // Update parent bookkeeping HasDeductibleItems flag
        var deductibleCount = await _bookkeepingItemRepository.CountDeductibleItemsAsync(bookkeeping.Id, cancellationToken);
        bookkeeping.HasDeductibleItems = deductibleCount > 0;
        bookkeeping.ModifiedAt = DateTime.UtcNow;
        await _bookkeepingRepository.UpdateAsync(bookkeeping);

        _logger.LogInfo("Item {BookkeepingItemId} marked as {Status} by {UserId} for Bookkeeping {BookkeepingId}.",
            request.BookkeepingItemId,
            request.IsDeductible ? "deductible" : "non-deductible",
            userId,
            bookkeeping.Id);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.EXPENSE_ITEM_MARKED_DEDUCTIBLE,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Information);

        return new MarkItemAsDeductibleResult
        {
            BookkeepingItemId = bookkeepingItem.Id,
            ItemName = bookkeepingItem.ItemName,
            IsDeductible = request.IsDeductible,
            BookkeepingId = bookkeeping.Id,
            HasDeductibleItems = bookkeeping.HasDeductibleItems ?? false
        };
    }
}
