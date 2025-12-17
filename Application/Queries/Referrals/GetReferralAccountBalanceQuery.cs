using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;

namespace Application.Queries.Referrals;

/// <summary>
/// Query to get user's referral account balance and statistics
/// </summary>
[Authorize(AuthorizationMethod.Read, AuthorizationResource.Referrals)]
public class GetReferralAccountBalanceQuery : IRequest<GetReferralAccountBalanceResult>
{
    public Guid UserId { get; set; }
}

public class GetReferralAccountBalanceResult
{
    public bool Success { get; set; }
    public decimal PendingBalance { get; set; }
    public decimal AvailableBalance { get; set; }
    public decimal TotalEarned { get; set; }
    public decimal TotalWithdrawn { get; set; }
    public int TotalReferrals { get; set; }
    public int ActiveReferrals { get; set; }
    public DateTime? LastCreditedAt { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class GetReferralAccountBalanceQueryValidator : AbstractValidator<GetReferralAccountBalanceQuery>
{
    public GetReferralAccountBalanceQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");
    }
}

public class GetReferralAccountBalanceQueryHandler : IRequestHandler<GetReferralAccountBalanceQuery, GetReferralAccountBalanceResult>
{
    private readonly IReferralService _referralService;

    public GetReferralAccountBalanceQueryHandler(IReferralService referralService)
    {
        _referralService = referralService;
    }

    public async Task<GetReferralAccountBalanceResult> Handle(GetReferralAccountBalanceQuery request, CancellationToken cancellationToken)
    {
        var account = await _referralService.GetReferralAccountAsync(request.UserId);

        if (account == null)
        {
            return new GetReferralAccountBalanceResult
            {
                Success = false,
                Message = "Referral account not found"
            };
        }

        return new GetReferralAccountBalanceResult
        {
            Success = true,
            PendingBalance = account.PendingBalance,
            AvailableBalance = account.AvailableBalance,
            TotalEarned = account.TotalEarned,
            TotalWithdrawn = account.TotalWithdrawn,
            TotalReferrals = account.TotalReferrals,
            ActiveReferrals = account.ActiveReferrals,
            LastCreditedAt = account.LastCreditedAt,
            Message = "Account balance retrieved successfully"
        };
    }
}
