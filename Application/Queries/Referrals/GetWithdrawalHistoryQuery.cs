using Application.DTOs.Referral;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Queries.Referrals;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.Referrals, AllowOwnerAccess = true)]
public class GetWithdrawalHistoryQuery : IRequest<IReadOnlyList<WithdrawalHistoryItemDto>>
{
    [JsonIgnore]
    public Guid UserId { get; set; }
}

public class GetWithdrawalHistoryQueryValidator : AbstractValidator<GetWithdrawalHistoryQuery>
{
    public GetWithdrawalHistoryQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");
    }
}

public class GetWithdrawalHistoryQueryHandler : IRequestHandler<GetWithdrawalHistoryQuery, IReadOnlyList<WithdrawalHistoryItemDto>>
{
    private readonly IReferralWithdrawalRepository _referralWithdrawalRepository;

    public GetWithdrawalHistoryQueryHandler(IReferralWithdrawalRepository referralWithdrawalRepository)
    {
        _referralWithdrawalRepository = referralWithdrawalRepository;
    }

    public async Task<IReadOnlyList<WithdrawalHistoryItemDto>> Handle(GetWithdrawalHistoryQuery request, CancellationToken cancellationToken)
    {
        // Repository returns withdrawals ordered by RequestedAt descending, with BankAccount included
        var withdrawals = await _referralWithdrawalRepository.GetByUserIdAsync(request.UserId);

        return withdrawals.Select(w => new WithdrawalHistoryItemDto
        {
            Id = w.Id,
            Reference = w.ReferenceNumber,
            Amount = w.Amount,
            Bank = w.BankAccount?.BankName ?? string.Empty,
            AccountName = w.BankAccount?.AccountName ?? string.Empty,
            AccountNumber = w.BankAccount?.AccountNumber ?? string.Empty,
            Status = w.Status.ToString(),
            DateRequested = w.RequestedAt,
            DatePaid = w.ProcessedAt
        }).ToList();
    }
}
