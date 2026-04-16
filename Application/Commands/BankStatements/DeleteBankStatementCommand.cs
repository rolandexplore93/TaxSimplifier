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

namespace Application.Commands.BankStatements;

[Authorize(AuthorizationMethod.Delete, AuthorizationResource.BankStatements, AllowOwnerAccess = true)]
public class DeleteBankStatementCommand : IRequest<Unit>
{
    [JsonIgnore]
    public Guid BankStatementId { get; set; }
}

public class DeleteBankStatementCommandValidator : AbstractValidator<DeleteBankStatementCommand>
{
    public DeleteBankStatementCommandValidator()
    {
        RuleFor(x => x.BankStatementId)
            .NotEmpty().WithMessage("Bank statement ID is required");
    }
}

public class DeleteBankStatementCommandHandler : IRequestHandler<DeleteBankStatementCommand, Unit>
{
    private readonly IBankStatementRepository _bankStatementRepository;
    private readonly IFeatureEntitlementRepository _featureEntitlementRepository;
    private readonly ICloudStorageService _cloudStorageService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public DeleteBankStatementCommandHandler(
        IBankStatementRepository bankStatementRepository,
        IFeatureEntitlementRepository featureEntitlementRepository,
        ICloudStorageService cloudStorageService,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _bankStatementRepository = bankStatementRepository;
        _featureEntitlementRepository = featureEntitlementRepository;
        _cloudStorageService = cloudStorageService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<Unit> Handle(DeleteBankStatementCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "DeleteBankStatement: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var bankStatement = await _bankStatementRepository.GetByIdAsync(request.BankStatementId);
        if (bankStatement == null)
        {
            throw new DomainException(
                userMessage: UserMessages.BankStatementNotFound,
                logMessage: $"BankStatement {request.BankStatementId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);
        }
        if (bankStatement.UserId != userId)
        {
            throw new DomainException(
                userMessage: UserMessages.Forbidden,
                logMessage: $"User {userId} attempted to delete BankStatement {request.BankStatementId} owned by {bankStatement.UserId}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.Forbidden);
        }
        if (!string.IsNullOrEmpty(bankStatement.CloudPublicId))
        {
            var deleteResult = await _cloudStorageService.DeleteFileAsync(bankStatement.CloudPublicId);
            if (!deleteResult)
            {
                // Continue with database deletion even if cloud storage deletion fails
                _logger.LogWarning("Failed to delete file from cloud storage: {PublicId}", bankStatement.CloudPublicId);
            }
        }

        await _bankStatementRepository.DeleteAsync(bankStatement);

        var entitlement = await _featureEntitlementRepository.GetByTaxFilingCaseAndFeatureTrackedAsync(bankStatement.TaxFilingCaseId, FeatureKey.BankStatementUpload, cancellationToken);
        if (entitlement != null && entitlement.UsedCount > 0)
        {
            entitlement.UsedCount--;
            entitlement.UpdatedAt = DateTime.UtcNow;
            await _featureEntitlementRepository.UpdateAsync(entitlement);
        }

        _logger.LogInfo("Bank statement deleted: {Id} for {Month}/{Year}", bankStatement.Id, bankStatement.Month, bankStatement.Year);
        await _auditService.LogWithPayloadAsync(
            AuditActionTags.BANK_STATEMENT_DELETED,
            userId,
            userContext.Email,
            userContext.Roles,
            userContext.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Warning);

        return Unit.Value;
    }
}
