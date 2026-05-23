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
public class UpdateBookkeepingStatusCommand : IRequest<UpdateBookkeepingStatusResult>
{
    public List<Guid> BookkeepingIds { get; set; } = new();
    public BookkeepingEntryStatus Status { get; set; }

    [JsonIgnore]
    public Guid UserId { get; set; }
}

public class UpdateBookkeepingStatusResult
{
    public int UpdatedCount { get; set; }
    public List<Guid> UpdatedIds { get; set; } = new();
    public List<Guid> NotFoundIds { get; set; } = new();
}

public class UpdateBookkeepingStatusCommandValidator : AbstractValidator<UpdateBookkeepingStatusCommand>
{
    public UpdateBookkeepingStatusCommandValidator()
    {
        RuleFor(x => x.BookkeepingIds)
            .NotEmpty().WithMessage("At least one bookkeeping ID is required")
            .Must(ids => ids.All(id => id != Guid.Empty))
            .WithMessage("All bookkeeping IDs must be valid");

        RuleFor(x => x.Status)
            .Must(s => s == BookkeepingEntryStatus.Submitted || s == BookkeepingEntryStatus.InReview || s == BookkeepingEntryStatus.Reconciled)
            .WithMessage("Invalid bookkeeping state provided.");
    }
}

public class UpdateBookkeepingStatusCommandHandler : IRequestHandler<UpdateBookkeepingStatusCommand, UpdateBookkeepingStatusResult>
{
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    // TaxPayer: can only submit their own records (receipt required)
    private static readonly string[] TaxPayerRoles =
    {
        UserRole.TaxPayer.ToString()
    };

    // Internal staff: can submit on behalf of any TP (receipt still required)
    private static readonly string[] InternalSubmitterRoles =
    {
        UserRole.Sales.ToString(),
        UserRole.CRO.ToString(),
        UserRole.Support.ToString(),
        UserRole.Admin.ToString()
    };

    // Roles that can set InReview or Reconciled
    private static readonly string[] ReviewerRoles =
    {
        UserRole.TaxExpertLead.ToString(),
        UserRole.TaxExpert.ToString(),
        UserRole.Admin.ToString()
    };

    public UpdateBookkeepingStatusCommandHandler(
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

    public async Task<UpdateBookkeepingStatusResult> Handle(UpdateBookkeepingStatusCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "UpdateBookkeepingStatus: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var userRoles = userContext.Roles?.ToList() ?? new List<string>();

        var isTaxPayer        = userRoles.Any(r => TaxPayerRoles.Contains(r));
        var isInternalStaff   = userRoles.Any(r => InternalSubmitterRoles.Contains(r));
        var isReviewer        = userRoles.Any(r => ReviewerRoles.Contains(r));
        var canSubmit         = isTaxPayer || isInternalStaff;

        // Gate: only submitters may set Submitted; only reviewers may set InReview/Reconciled
        if (request.Status == BookkeepingEntryStatus.Submitted && !canSubmit)
        {
            throw new DomainException(
                userMessage: UserMessages.ActionNotAllowed,
                logMessage: $"UpdateBookkeepingStatus: User {userId}, user role cannot set Submitted status",
                errorCode: ErrorCodes.InsufficientPermissions,
                statusCode: StatusCodes.Forbidden);
        }

        if ((request.Status == BookkeepingEntryStatus.InReview || request.Status == BookkeepingEntryStatus.Reconciled) && !isReviewer)
        {
            throw new DomainException(
                userMessage: UserMessages.ActionNotAllowed,
                logMessage: $"UpdateBookkeepingStatus: User {userId}, user role cannot set {request.Status} status",
                errorCode: ErrorCodes.InsufficientPermissions,
                statusCode: StatusCodes.Forbidden);
        }

        var records = (await _bookkeepingRepository.GetByIdsAsync(request.BookkeepingIds, cancellationToken)).ToList();
        var foundIds = records.Select(r => r.Id).ToHashSet();

        var result = new UpdateBookkeepingStatusResult
        {
            NotFoundIds = request.BookkeepingIds.Where(id => !foundIds.Contains(id)).ToList()
        };

        // TaxPayer: ownership check first, then receipt check across the whole batch they own
        if (isTaxPayer && !isInternalStaff)
        {
            var notOwned = records.Where(r => r.UserId != userId).ToList();
            if (notOwned.Any())
            {
                var notOwnedIds = string.Join(", ", notOwned.Select(r => r.Id));
                throw new DomainException(
                    userMessage: $"You can only update your own bookkeeping entries.",
                    logMessage: $"UpdateBookkeepingStatus: TP {userId} attempted to update records they don't own: [{notOwnedIds}]",
                    errorCode: ErrorCodes.InsufficientPermissions,
                    statusCode: StatusCodes.Forbidden);
            }

            var ownedRecords = records;

            // Reject entire TP batch if any owned record lacks a receipt
            var missingReceipt = ownedRecords.Where(r => !r.IsFileUploaded).ToList();
            if (missingReceipt.Any())
            {
                var missingIds = string.Join(", ", missingReceipt.Select(r => r.Id));
                throw new DomainException(
                    userMessage: $"You can only submit entries that have a receipt uploaded. " +
                                 $"The following entries are missing a receipt: {missingIds}. " +
                                 $"Please upload a receipt for each entry before submitting or submit only entries that have receipt.",
                    logMessage: $"UpdateBookkeepingStatus: TP {userId} attempted to submit entries without receipts: [{missingIds}]",
                    errorCode: ErrorCodes.PrerequisiteNotMet,
                    statusCode: StatusCodes.BadRequest);
            }

            foreach (var record in ownedRecords)
            {
                record.BookkeepingEntryStatus = request.Status;
                record.ModifiedAt = DateTime.UtcNow;
                result.UpdatedIds.Add(record.Id);
            }

            foreach (var record in ownedRecords)
                await _bookkeepingRepository.UpdateAsync(record);
        }
        else
        {
            // Internal staff (Sales/CRO/Support) or Reviewers: no ownership restriction
            // For Submitted status, reject the entire request if any record lacks a receipt
            if (request.Status == BookkeepingEntryStatus.Submitted)
            {
                var missingReceipt = records.Where(r => !r.IsFileUploaded).ToList();
                if (missingReceipt.Any())
                {
                    var missingIds = string.Join(", ", missingReceipt.Select(r => r.Id));
                    throw new DomainException(
                        userMessage: $"You can only submit entries that have a receipt uploaded. " +
                                     $"The following entries are missing a receipt: {missingIds}. " +
                                     $"Please upload a receipt for each entry before submitting or submit only entries that have receipt..",
                        logMessage: $"UpdateBookkeepingStatus: User {userId} attempted to submit entries without receipts: [{missingIds}]",
                        errorCode: ErrorCodes.PrerequisiteNotMet,
                        statusCode: StatusCodes.BadRequest);
                }
            }

            foreach (var record in records)
            {
                record.BookkeepingEntryStatus = request.Status;
                record.ModifiedAt = DateTime.UtcNow;
            }

            foreach (var record in records)
                await _bookkeepingRepository.UpdateAsync(record);

            result.UpdatedIds = records.Select(r => r.Id).ToList();
        }

        result.UpdatedCount = result.UpdatedIds.Count;

        _logger.LogInfo("BookkeepingStatus updated to {Status} for {Count} records by user {UserId}", request.Status, result.UpdatedCount, userId);

        var auditTag = request.Status switch
        {
            BookkeepingEntryStatus.Reconciled => AuditActionTags.INCOME_RECONCILED,
            _ => AuditActionTags.INCOME_UPDATED
        };

        await _auditService.LogWithPayloadAsync(
            auditTag,
            userId,
            userContext.Email,
            userContext.Roles,
            userContext.IpAddress,
            null,
            null,
            new { request.Status, UpdatedIds = result.UpdatedIds, result.UpdatedCount },
            AuditSeverity.Information);

        return result;
    }
}
