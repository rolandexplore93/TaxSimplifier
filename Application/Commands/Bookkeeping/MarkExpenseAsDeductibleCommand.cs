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

/// <summary>
/// Command for Tax Experts/Admins to mark expenses as deductible
/// Only accessible by TaxExpert, TaxExpertLead, and Admin roles
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.TaxReturns)]
public class MarkExpenseAsDeductibleCommand : IRequest<Unit>
{
    [JsonIgnore]
    public Guid BookkeepingId { get; set; }

    public bool IsDeductible { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class MarkExpenseAsDeductibleCommandValidator : AbstractValidator<MarkExpenseAsDeductibleCommand>
{
    public MarkExpenseAsDeductibleCommandValidator()
    {
        RuleFor(x => x.BookkeepingId)
            .NotEmpty().WithMessage("Bookkeeping ID is required");
    }
}

public class MarkExpenseAsDeductibleCommandHandler : IRequestHandler<MarkExpenseAsDeductibleCommand, Unit>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public MarkExpenseAsDeductibleCommandHandler(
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

    public async Task<Unit> Handle(MarkExpenseAsDeductibleCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "MarkExpenseAsDeductible: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        // Verify user has appropriate role
        var allowedRoles = new[] { "Admin", "TaxExpertLead", "TaxExpert" };
        if (!userContext.Roles.Any(r => allowedRoles.Contains(r)))
        {
            throw new DomainException(
                userMessage: "Only tax experts and administrators can mark expenses as deductible",
                logMessage: $"User {userId} with roles [{string.Join(", ", userContext.Roles)}] attempted to mark expense as deductible",
                errorCode: "INSUFFICIENT_PERMISSIONS",
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        var bookkeeping = await _bookkeepingRepository.GetByIdAsync(request.BookkeepingId);
        if (bookkeeping == null)
        {
            throw new DomainException(
                userMessage: "Bookkeeping record not found",
                logMessage: $"Bookkeeping {request.BookkeepingId} not found",
                errorCode: "BOOKKEEPING_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        // Only expenses can be marked as deductible
        if (bookkeeping.BookkeepingType != BookkeepingType.Expense)
        {
            throw new DomainException(
                userMessage: "Only expense records can be marked as deductible",
                logMessage: $"Attempted to mark {bookkeeping.BookkeepingType} record as deductible",
                errorCode: "INVALID_OPERATION",
                statusCode: StatusCodes.BadRequestExceptionCode);
        }

        bookkeeping.IsDeductible = request.IsDeductible;
        bookkeeping.ModifiedAt = DateTime.UtcNow;

        await _bookkeepingRepository.UpdateAsync(bookkeeping);

        _logger.LogInfo("Expense {BookkeepingId} marked as {Status} by {UserId}",
                  request.BookkeepingId,
              request.IsDeductible ? "deductible" : "non-deductible",
             userId);

        await _auditService.LogAsync(
            AuditActionTags.EXPENSE_BOOKKEEPING_MARKED_DEDUCTIBLE,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            $"Expense {request.BookkeepingId} marked as {(request.IsDeductible ? "deductible" : "non-deductible")}",
            AuditSeverity.Information);

        return Unit.Value;
    }
}
