using Application.DTOs.Referral;
using Application.Interfaces;
using Application.Settings;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;
using Microsoft.Extensions.Options;
using System.Text.Json.Serialization;

namespace Application.Queries.Referrals;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.Referrals, AllowOwnerAccess = true)]
public class GetReferralDashboardQuery : IRequest<ReferralDashboardDto>
{
    [JsonIgnore]
    public Guid UserId { get; set; }
}

public class GetReferralDashboardQueryValidator : AbstractValidator<GetReferralDashboardQuery>
{
    public GetReferralDashboardQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");
    }
}

public class GetReferralDashboardQueryHandler : IRequestHandler<GetReferralDashboardQuery, ReferralDashboardDto>
{
    private readonly IReferralAccountRepository _referralAccountRepository;
    private readonly IReferralCodeRepository _referralCodeRepository;
    private readonly IBankAccountRepository _bankAccountRepository;
    private readonly IReferralWithdrawalRepository _referralWithdrawalRepository;
    private readonly IReferralTrackingRepository _referralTrackingRepository;
    private readonly ReferralSettings _referralSettings;
    private readonly AppSettings _appSettings;

    public GetReferralDashboardQueryHandler(
        IReferralAccountRepository referralAccountRepository,
        IReferralCodeRepository referralCodeRepository,
        IBankAccountRepository bankAccountRepository,
        IReferralWithdrawalRepository referralWithdrawalRepository,
        IReferralTrackingRepository referralTrackingRepository,
        IOptions<ReferralSettings> referralSettings,
        IOptions<AppSettings> appSettings)
    {
        _referralAccountRepository = referralAccountRepository;
        _referralCodeRepository = referralCodeRepository;
        _bankAccountRepository = bankAccountRepository;
        _referralWithdrawalRepository = referralWithdrawalRepository;
        _referralTrackingRepository = referralTrackingRepository;
        _referralSettings = referralSettings.Value;
        _appSettings = appSettings.Value;
    }

    public async Task<ReferralDashboardDto> Handle(GetReferralDashboardQuery request, CancellationToken cancellationToken)
    {
        var referralAccount = await _referralAccountRepository.GetByUserIdAsync(request.UserId);
        var referralCode = await _referralCodeRepository.GetByUserIdAsync(request.UserId);
        var bankAccounts = await _bankAccountRepository.GetByUserIdAsync(request.UserId);
        var dailyWithdrawalCount = await _referralWithdrawalRepository.GetTodayWithdrawalCountAsync(request.UserId);
        var referralRecords = await _referralTrackingRepository.GetReferralRecordsWithUserInfoAsync(request.UserId);

        var code = referralCode?.Code ?? string.Empty;
        var referralLink = string.IsNullOrEmpty(code) || string.IsNullOrEmpty(_appSettings.BaseFrontendUrl)
            ? string.Empty
            : $"{_appSettings.BaseFrontendUrl}/register?ref={code}";

        var canWithdrawToday = dailyWithdrawalCount < _referralSettings.MaxDailyWithdrawals;

        return new ReferralDashboardDto
        {
            ReferralCode = code,
            ReferralLink = referralLink,
            AvailableBalance = referralAccount?.AvailableBalance ?? 0,
            PendingBalance = referralAccount?.PendingBalance ?? 0,
            TotalEarnings = referralAccount?.TotalEarned ?? 0,
            TotalWithdrawn = referralAccount?.TotalWithdrawn ?? 0,
            TotalReferrals = referralAccount?.TotalReferrals ?? 0,
            ActiveReferrals = referralAccount?.ActiveReferrals ?? 0,
            DailyWithdrawalCount = dailyWithdrawalCount,
            CanWithdrawToday = canWithdrawToday,
            MinimumWithdrawalAmount = _referralSettings.MinimumWithdrawalAmount,
            BankAccounts = bankAccounts.Select(b => new BankAccountDto
            {
                Id = b.Id,
                AccountNumber = b.AccountNumber,
                AccountName = b.AccountName,
                BankName = b.BankName
            }).ToList(),
            ReferralRecords = referralRecords.Select(r => new ReferralRecordDto
            {
                Name = r.RefereeName,
                BonusType = r.BonusType.ToString(),
                DateInitiated = r.DateInitiated,
                RewardStatus = r.Status == ReferralTransactionStatus.Credited ? "Rewarded" : "Pending",
                RewardEarned = r.BonusAmountEarned
            }).ToList()
        };
    }
}
