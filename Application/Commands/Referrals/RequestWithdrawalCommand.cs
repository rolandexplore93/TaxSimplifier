using Application.Common.Logging;
using Application.DTOs.Referral;
using Application.Exceptions;
using Application.Interfaces;
using Application.Settings;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Common;
using Domain.Entities;
using Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Referrals;

[Authorize(AuthorizationMethod.Write, AuthorizationResource.Referrals, AllowOwnerAccess = true)]
public class RequestWithdrawalCommand : IRequest<WithdrawalResultDto>
{
    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero")]
    public decimal Amount { get; set; }

    [Required]
    [MaxLength(20)]
    public string AccountNumber { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string AccountName { get; set; } = string.Empty;

    [Required]
    [MaxLength(100)]
    public string BankName { get; set; } = string.Empty;

    [MaxLength(10)]
    public string? BankCode { get; set; }

    [JsonIgnore]
    public Guid UserId { get; set; }
}

public class RequestWithdrawalCommandValidator : AbstractValidator<RequestWithdrawalCommand>
{
    public RequestWithdrawalCommandValidator()
    {
        RuleFor(x => x.Amount)
            .GreaterThan(0).WithMessage("Amount must be greater than zero");

        RuleFor(x => x.AccountNumber)
            .NotEmpty().WithMessage("Account number is required")
            .MaximumLength(20).WithMessage("Account number cannot exceed 20 characters")
            .Matches(@"^\d+$").WithMessage("Account number must contain only digits");

        RuleFor(x => x.AccountName)
            .NotEmpty().WithMessage("Account name is required")
            .MaximumLength(100).WithMessage("Account name cannot exceed 100 characters");

        RuleFor(x => x.BankName)
            .NotEmpty().WithMessage("Bank name is required")
            .MaximumLength(100).WithMessage("Bank name cannot exceed 100 characters");

        RuleFor(x => x.BankCode)
            .MaximumLength(10).WithMessage("Bank code cannot exceed 10 characters")
            .When(x => !string.IsNullOrWhiteSpace(x.BankCode));
    }
}

public class RequestWithdrawalCommandHandler : IRequestHandler<RequestWithdrawalCommand, WithdrawalResultDto>
{
    private readonly IReferralAccountRepository _referralAccountRepository;
    private readonly IBankAccountRepository _bankAccountRepository;
    private readonly IReferralWithdrawalRepository _referralWithdrawalRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly IAuditService _auditService;
    private readonly ILoggerManager _logger;
    private readonly ReferralSettings _referralSettings;

    public RequestWithdrawalCommandHandler(
        IReferralAccountRepository referralAccountRepository,
        IBankAccountRepository bankAccountRepository,
        IReferralWithdrawalRepository referralWithdrawalRepository,
        ICurrentUserService currentUserService,
        IAuditService auditService,
        ILoggerManager logger,
        IOptions<ReferralSettings> referralSettings)
    {
        _referralAccountRepository = referralAccountRepository;
        _bankAccountRepository = bankAccountRepository;
        _referralWithdrawalRepository = referralWithdrawalRepository;
        _currentUserService = currentUserService;
        _auditService = auditService;
        _logger = logger;
        _referralSettings = referralSettings.Value;
    }

    public async Task<WithdrawalResultDto> Handle(RequestWithdrawalCommand request, CancellationToken cancellationToken)
    {
        // Check daily withdrawal limit
        var todayWithdrawalCount = await _referralWithdrawalRepository.GetTodayWithdrawalCountAsync(request.UserId);
        if (todayWithdrawalCount >= _referralSettings.MaxDailyWithdrawals)
        {
            throw new DomainException(
                userMessage: "You have reached your daily withdrawal limit. Please try again tomorrow.",
                logMessage: $"User {request.UserId} exceeded daily withdrawal limit",
                errorCode: ErrorCodes.DailyWithdrawalLimitExceeded,
                statusCode: StatusCodes.TooManyRequests);
        }

        // Check minimum withdrawal amount
        if (request.Amount < _referralSettings.MinimumWithdrawalAmount)
        {
            throw new DomainException(
                userMessage: $"Minimum withdrawal amount is {_referralSettings.MinimumWithdrawalAmount:N0} NGN",
                logMessage: $"User {request.UserId} attempted withdrawal below minimum: {request.Amount}",
                errorCode: ErrorCodes.WithdrawalBelowMinimum,
                statusCode: StatusCodes.BadRequest);
        }

        // Get referral account and check balance
        var referralAccount = await _referralAccountRepository.GetByUserIdAsync(request.UserId);
        if (referralAccount == null)
        {
            throw new DomainException(
                userMessage: "Referral account not found",
                logMessage: $"Referral account not found for user {request.UserId}",
                errorCode: ErrorCodes.ReferralAccountNotFound,
                statusCode: StatusCodes.NotFound);
        }

        if (referralAccount.AvailableBalance < request.Amount)
        {
            throw new DomainException(
                userMessage: $"Insufficient balance. Your available balance is {referralAccount.AvailableBalance:N2} NGN",
                logMessage: $"User {request.UserId} attempted withdrawal of {request.Amount} with balance {referralAccount.AvailableBalance}",
                errorCode: ErrorCodes.InsufficientBalance,
                statusCode: StatusCodes.BadRequest);
        }

        // Find or create bank account
        var bankAccount = await _bankAccountRepository.FindExistingAccountAsync(
            request.UserId, 
            request.AccountNumber, 
            request.BankName);

        if (bankAccount == null)
        {
            bankAccount = new BankAccount
            {
                Id = UUID.CreateVersion7(),
                UserId = request.UserId,
                AccountNumber = request.AccountNumber,
                AccountName = request.AccountName,
                BankName = request.BankName,
                BankCode = request.BankCode,
                IsDeleted = false,
                CreatedAt = DateTime.UtcNow
            };
            await _bankAccountRepository.CreateAsync(bankAccount);
            _logger.LogInfo("Created new bank account for user {UserId}: {BankName} - {AccountNumber}", 
                request.UserId, request.BankName, request.AccountNumber);
        }
        else
        {
            if (bankAccount.AccountName != request.AccountName || bankAccount.BankCode != request.BankCode)
            {
                bankAccount.AccountName = request.AccountName;
                bankAccount.BankCode = request.BankCode;
                bankAccount.UpdatedAt = DateTime.UtcNow;
                await _bankAccountRepository.UpdateAsync(bankAccount);
            }
        }

        var referenceNumber = $"WD{DateTime.UtcNow:yyyyMMdd}{Guid.NewGuid().ToString("N")[..8].ToUpper()}";

        var withdrawal = new ReferralWithdrawal
        {
            Id = UUID.CreateVersion7(),
            UserId = request.UserId,
            BankAccountId = bankAccount.Id,
            Amount = request.Amount,
            Status = WithdrawalStatus.Pending,
            RequestedAt = DateTime.UtcNow,
            ReferenceNumber = referenceNumber
        };

        await _referralWithdrawalRepository.CreateAsync(withdrawal);

        referralAccount.AvailableBalance -= request.Amount;
        referralAccount.UpdatedAt = DateTime.UtcNow;
        await _referralAccountRepository.UpdateAsync(referralAccount);

        // Audit log
        await _auditService.LogAsync(
            AuditActionTags.REFERRAL_WITHDRAWAL_REQUESTED,
            request.UserId,
            null,
            null,
            (await _currentUserService.GetCurrentUserContextAsync())?.IpAddress,
            null,
            null,
            $"Withdrawal requested: {request.Amount:N2} NGN to {request.BankName} - {request.AccountNumber}, Ref: {referenceNumber}",
            AuditSeverity.Information);

        _logger.LogInfo("Withdrawal request created for user {UserId}: {Amount} NGN, Ref: {Reference}",
            request.UserId, request.Amount, referenceNumber);

        return new WithdrawalResultDto
        {
            Success = true,
            Message = "Withdrawal request submitted successfully. It will be processed within 24-48 hours.",
            WithdrawalId = withdrawal.Id,
            ReferenceNumber = referenceNumber,
            NewAvailableBalance = referralAccount.AvailableBalance
        };
    }
}
