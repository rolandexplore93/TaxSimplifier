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
            userMessage: "User not authenticated",
            logMessage: "DeleteBankStatement: User ID is null",
            errorCode: "AUTH_USER_NOT_FOUND",
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var bankStatement = await _bankStatementRepository.GetByIdAsync(request.BankStatementId);
        if (bankStatement == null)
        {
            throw new DomainException(
                userMessage: "Bank statement not found",
                logMessage: $"BankStatement {request.BankStatementId} not found",
                errorCode: "BANK_STATEMENT_NOT_FOUND",
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        // Verify ownership
        if (bankStatement.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to bank statement",
                logMessage: $"User {userId} attempted to delete BankStatement {request.BankStatementId} owned by {bankStatement.UserId}",
                errorCode: "UNAUTHORIZED_ACCESS",
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        // Delete from Cloudinary if public ID exists
        if (!string.IsNullOrEmpty(bankStatement.CloudinaryPublicId))
        {
            var deleteResult = await _cloudStorageService.DeleteFileAsync(bankStatement.CloudinaryPublicId);
            if (!deleteResult)
            {
                _logger.LogWarning("Failed to delete file from Cloudinary: {PublicId}", bankStatement.CloudinaryPublicId);
                // Continue with database deletion even if Cloudinary deletion fails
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
