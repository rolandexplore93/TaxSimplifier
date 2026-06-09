using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Behaviors;
using Domain.Entities;
using Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using AppStatusCodes = Application.Exceptions.StatusCodes;

namespace Presentation.Controllers;

/// <summary>
/// Secure download proxy for cloud-stored files. Replaces direct signed URL exposure.
/// Security layers enforced:
///   - JWT authentication (via [Authorize])
///   - Ownership verification (user must own the resource)
///   - IP-aware audit logging (every download logged with requester IP)
///   - Application-level decryption (AES-256-GCM files decrypted server-side)
/// </summary>
[Authorize]
[ApiController]
[Route("api/files")]
public class FileDownloadController : ControllerBase
{
    private readonly IMediaRepository _mediaRepository;
    private readonly IBankStatementRepository _bankStatementRepository;
    private readonly IBookkeepingRepository _bookkeepingRepository;
    private readonly ICloudStorageService _cloudStorageService;
    private readonly IFileEncryptionService _fileEncryptionService;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;
    private static readonly HashSet<string> ElevatedDownloadRoles = new(StringComparer.OrdinalIgnoreCase)
    {
        UserRole.TaxExpert.ToString(),
        UserRole.TaxExpertLead.ToString(),
        UserRole.TaxPractitioner.ToString(),
        UserRole.Admin.ToString(),
        UserRole.Support.ToString(),
        UserRole.Developer.ToString()
    };

    public FileDownloadController(
        IMediaRepository mediaRepository,
        IBankStatementRepository bankStatementRepository,
        IBookkeepingRepository bookkeepingRepository,
        ICloudStorageService cloudStorageService,
        IFileEncryptionService fileEncryptionService,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILoggerManager logger)
    {
        _mediaRepository = mediaRepository;
        _bankStatementRepository = bankStatementRepository;
        _bookkeepingRepository = bookkeepingRepository;
        _cloudStorageService = cloudStorageService;
        _fileEncryptionService = fileEncryptionService;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
    }

    /// <summary>
    /// Download a media file (receipt/proof) through the secure proxy.
    /// Authenticates user, verifies ownership, decrypts if encrypted, and streams the file.
    /// </summary>
    [HttpGet("media/{id}")]
    public async Task<IActionResult> DownloadMedia(Guid id)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "FileDownload/Media: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: AppStatusCodes.Unauthorized);

        var hasElevatedAccess = userContext.Roles.Any(r => ElevatedDownloadRoles.Contains(r));

        var media = await _mediaRepository.GetByIdAsync(id);
        if (media == null)
        {
            throw new DomainException(
                userMessage: UserMessages.FileNotFound,
                logMessage: $"Media {id} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: AppStatusCodes.NotFound);
        }

        var bookkeeping = await _bookkeepingRepository.GetByIdAsync(media.BookkeepingId);
        if (bookkeeping == null || (!hasElevatedAccess && bookkeeping.UserId != userId))
        {
            throw new DomainException(
                userMessage: UserMessages.Forbidden,
                logMessage: $"User {userId} attempted to download Media {id}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: AppStatusCodes.Forbidden);
        }

        var downloadResult = await _cloudStorageService.DownloadFileAsync(media.CloudPublicId);
        var decryptedStream = await _fileEncryptionService.DecryptAsync(downloadResult.Content);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.FILE_DOWNLOADED,
            userId,
            userContext.Email,
            userContext.Roles,
            userContext.IpAddress,
            userContext.UserAgent,
            null,
            new { MediaId = id, BookkeepingId = media.BookkeepingId, FileName = media.OriginalFileName },
            AuditSeverity.Information);

        _logger.LogInfo("File downloaded: Media {MediaId} by User {UserId} from IP {IpAddress}", id, userId, userContext.IpAddress);

        var fileName = media.OriginalFileName ?? $"file{Path.GetExtension(media.CloudPublicId)}";
        return File(decryptedStream, downloadResult.ContentType, fileName);
    }

    /// <summary>
    /// Download a bank statement through the secure proxy.
    /// Authenticates user, verifies ownership, decrypts if encrypted, and streams the file.
    /// </summary>
    [HttpGet("bank-statement/{id}")]
    public async Task<IActionResult> DownloadBankStatement(Guid id)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "FileDownload/BankStatement: User ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: AppStatusCodes.Unauthorized);

        var hasElevatedAccess = userContext.Roles.Any(r => ElevatedDownloadRoles.Contains(r));

        var statement = await _bankStatementRepository.GetByIdAsync(id);
        if (statement == null)
        {
            throw new DomainException(
                userMessage: UserMessages.BankStatementNotFound,
                logMessage: $"BankStatement {id} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: AppStatusCodes.NotFound);
        }

        if (!hasElevatedAccess && statement.UserId != userId)
        {
            throw new DomainException(
                userMessage: UserMessages.Forbidden,
                logMessage: $"User {userId} attempted to download BankStatement {id}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: AppStatusCodes.Forbidden);
        }

        var downloadResult = await _cloudStorageService.DownloadFileAsync(statement.CloudPublicId);
        var decryptedStream = await _fileEncryptionService.DecryptAsync(downloadResult.Content);

        await _auditService.LogWithPayloadAsync(
            AuditActionTags.FILE_DOWNLOADED,
            userId,
            userContext.Email,
            userContext.Roles,
            userContext.IpAddress,
            userContext.UserAgent,
            null,
            new { BankStatementId = id, statement.TaxFilingCaseId, statement.FileName, statement.BankName },
            AuditSeverity.Information);

        _logger.LogInfo("File downloaded: BankStatement {BankStatementId} by User {UserId} from IP {IpAddress}",
            id, userId, userContext.IpAddress);

        var fileName = statement.FileName ?? $"bank-statement{Path.GetExtension(statement.CloudPublicId)}";
        return File(decryptedStream, downloadResult.ContentType, fileName);
    }
}
