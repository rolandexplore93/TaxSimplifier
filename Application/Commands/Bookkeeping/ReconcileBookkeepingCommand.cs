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
/// Command for Tax Experts/Admins to mark bookkeeping records as reconciled
/// Only accessible by TaxExpert, TaxExpertLead, and Admin roles
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.TaxReturns)]
public class ReconcileBookkeepingCommand : IRequest<Unit>
{
    [JsonIgnore]
    public Guid BookkeepingId { get; set; }

    public bool IsReconciled { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class ReconcileBookkeepingCommandValidator : AbstractValidator<ReconcileBookkeepingCommand>
{
    public ReconcileBookkeepingCommandValidator()
    {
        RuleFor(x => x.BookkeepingId)
            .NotEmpty().WithMessage("Bookkeeping ID is required");
    }
}

public class ReconcileBookkeepingCommandHandler : IRequestHandler<ReconcileBookkeepingCommand, Unit>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public ReconcileBookkeepingCommandHandler(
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

    public async Task<Unit> Handle(ReconcileBookkeepingCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "User not authenticated",
            logMessage: "ReconcileBookkeeping: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        // Verify user has appropriate role
        var allowedRoles = new[] { "Admin", "TaxExpertLead", "TaxExpert" };
        if (!userContext.Roles.Any(r => allowedRoles.Contains(r)))
        {
            throw new DomainException(
                userMessage: "Only tax experts and administrators can reconcile bookkeeping records",
                logMessage: $"User {userId} with roles [{string.Join(", ", userContext.Roles)}] attempted to reconcile bookkeeping",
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

        bookkeeping.IsReconciled = request.IsReconciled;
        bookkeeping.ModifiedAt = DateTime.UtcNow;

        await _bookkeepingRepository.UpdateAsync(bookkeeping);

        _logger.LogInfo("Bookkeeping {BookkeepingId} marked as {Status} by {UserId}",
            request.BookkeepingId,
            request.IsReconciled ? "reconciled" : "not reconciled",
            userId);

        await _auditService.LogAsync(
            bookkeeping.BookkeepingType == BookkeepingType.Inflow ? AuditActionTags.INCOME_BOOKKEEPING_RECONCILED : AuditActionTags.EXPENSE_BOOKKEEPING_RECONCILED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            $"Bookkeeping {request.BookkeepingId} marked as {(request.IsReconciled ? "reconciled" : "not reconciled")}",
            AuditSeverity.Information);

        return Unit.Value;
    }
}
