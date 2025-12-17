using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Queries.Referrals;

/// <summary>
/// Query to get user's referral transaction history
/// </summary>
[Authorize(AuthorizationMethod.Read, AuthorizationResource.Referrals)]
public class GetReferralTransactionsQuery : IRequest<GetReferralTransactionsResult>
{
    public Guid UserId { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class GetReferralTransactionsResult
{
    public bool Success { get; set; }
    public IEnumerable<TransactionInfo> Transactions { get; set; } = new List<TransactionInfo>();
    public int TotalCount { get; set; }
    public int Page { get; set; }
    public int PageSize { get; set; }
    public string Message { get; set; } = string.Empty;
}

public class TransactionInfo
{
    public Guid TransactionId { get; set; }
    public ReferralTransactionType TransactionType { get; set; }
    public ServiceType? ServiceType { get; set; }
    public decimal Amount { get; set; }
    public ReferralTransactionStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? CreditedAt { get; set; }
    public string? Notes { get; set; }
}

public class GetReferralTransactionsQueryValidator : AbstractValidator<GetReferralTransactionsQuery>
{
    public GetReferralTransactionsQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");

        RuleFor(x => x.Page)
            .GreaterThan(0)
            .WithMessage("Page must be greater than zero");

        RuleFor(x => x.PageSize)
            .GreaterThan(0)
            .LessThanOrEqualTo(100)
            .WithMessage("Page size must be between 1 and 100");
    }
}

public class GetReferralTransactionsQueryHandler : IRequestHandler<GetReferralTransactionsQuery, GetReferralTransactionsResult>
{
    private readonly IReferralService _referralService;

    public GetReferralTransactionsQueryHandler(IReferralService referralService)
    {
        _referralService = referralService;
    }

    public async Task<GetReferralTransactionsResult> Handle(GetReferralTransactionsQuery request, CancellationToken cancellationToken)
    {
        var transactions = await _referralService.GetUserTransactionsAsync(
            request.UserId,
            request.Page,
            request.PageSize);

        var transactionInfos = transactions.Select(t => new TransactionInfo
        {
            TransactionId = t.Id,
            TransactionType = t.TransactionType,
            ServiceType = t.ServiceType,
            Amount = t.Amount,
            Status = t.Status,
            CreatedAt = t.CreatedAt,
            CreditedAt = t.CreditedAt,
            Notes = t.Notes
        }).ToList();

        return new GetReferralTransactionsResult
        {
            Success = true,
            Transactions = transactionInfos,
            TotalCount = transactionInfos.Count,
            Page = request.Page,
            PageSize = request.PageSize,
            Message = "Transactions retrieved successfully"
        };
    }
}
