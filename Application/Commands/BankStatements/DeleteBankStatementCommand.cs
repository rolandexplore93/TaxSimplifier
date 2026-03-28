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

[Authorize(AuthorizationMethod.Delete, AuthorizationResource.TaxDocuments, AllowOwnerAccess = true)]
public class DeleteBankStatementCommand : IRequest<Unit>
{
    [JsonIgnore]
    public Guid BankStatementId { get; set; }

    [JsonIgnore]
    public string? IpAddress { get; set; }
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
    private readonly ICloudStorageService _cloudStorageService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;
    private readonly IAuditService _auditService;

    public DeleteBankStatementCommandHandler(
        IBankStatementRepository bankStatementRepository,
        ICloudStorageService cloudStorageService,
        ICurrentUserService currentUserService,
        ILoggerManager logger,
        IAuditService auditService)
    {
        _bankStatementRepository = bankStatementRepository;
        _cloudStorageService = cloudStorageService;
        _currentUserService = currentUserService;
        _logger = logger;
        _auditService = auditService;
    }

    public async Task<Unit> Handle(DeleteBankStatementCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "DeleteBankStatement: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var bankStatement = await _bankStatementRepository.GetByIdAsync(request.BankStatementId);
        if (bankStatement == null)
        {
            throw new DomainException(
                userMessage: "Bank statement not found",
                logMessage: $"BankStatement {request.BankStatementId} not found",
                errorCode: ErrorCodes.BankStatementNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }
        if (bankStatement.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to resource",
                logMessage: $"User {userId} attempted to delete BankStatement {request.BankStatementId} owned by {bankStatement.UserId}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.ForbiddenExceptionCode);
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
        _logger.LogInfo("Bank statement deleted: {Id} for {Month}/{Year}", bankStatement.Id, bankStatement.Month, bankStatement.Year);
        await _auditService.LogWithPayloadAsync(
            AuditActionTags.BANK_STATEMENT_DELETED,
            userId,
            userContext.Email,
            userContext.Roles,
            request.IpAddress,
            null,
            null,
            request,
            AuditSeverity.Warning);

        return Unit.Value;
    }
}
