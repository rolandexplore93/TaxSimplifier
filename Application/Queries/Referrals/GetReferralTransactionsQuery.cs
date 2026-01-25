//using Application.Interfaces;
//using Authorization.Attributes;
//using Authorization.Models;
//using Domain.Enums;
//using FluentValidation;
//using MediatR;

//namespace Application.Queries.Referrals;

///// <summary>
///// Get user's referral bonus transaction history
///// </summary>
//[Authorize(AuthorizationMethod.Read, AuthorizationResource.Referrals)]
//public class GetReferralTransactionsQuery : IRequest<GetReferralTransactionsResult>
//{
//    public Guid UserId { get; set; }
//    public int Page { get; set; } = 1;
//    public int PageSize { get; set; } = 20;
//}

//public class GetReferralTransactionsResult
//{
//    public IEnumerable<ReferralTransactionInfo> Transactions { get; set; } = new List<ReferralTransactionInfo>();
//    public int TotalCount { get; set; }
//    public int Page { get; set; }
//    public int PageSize { get; set; }
//}

//public class ReferralTransactionInfo
//{
//    public Guid TransactionId { get; set; }
//    public ReferralBonusType BonusType { get; set; }
//    public ServiceType? ServiceType { get; set; }
//    public decimal Amount { get; set; }
//    public ReferralTransactionStatus Status { get; set; }
//    public DateTime CreatedAt { get; set; }
//    public DateTime? CreditedAt { get; set; }
//    public string? Notes { get; set; }
//}

//public class GetReferralTransactionsQueryValidator : AbstractValidator<GetReferralTransactionsQuery>
//{
//    public GetReferralTransactionsQueryValidator()
//    {
//        RuleFor(x => x.UserId)
//            .NotEmpty()
//            .WithMessage("User ID is required");

//        RuleFor(x => x.Page)
//            .GreaterThan(0)
//            .WithMessage("Page must be greater than zero");

//        RuleFor(x => x.PageSize)
//            .GreaterThan(0)
//            .LessThanOrEqualTo(100)
//            .WithMessage("Page size must be between 1 and 100");//
//    }
//}

//public class GetReferralTransactionsQueryHandler : IRequestHandler<GetReferralTransactionsQuery, GetReferralTransactionsResult>
//{
//    private readonly IReferralService _referralService;

//    public GetReferralTransactionsQueryHandler(IReferralService referralService)
//    {
//        _referralService = referralService;
//    }

//    public async Task<GetReferralTransactionsResult> Handle(GetReferralTransactionsQuery request, CancellationToken cancellationToken)
//    {
//        var transactions = await _referralService.GetUserBonusTransactionsAsync(
//            request.UserId,
//            request.Page,
//            request.PageSize);

//        var transactionInfos = transactions.Select(t => new ReferralTransactionInfo
//        {
//            TransactionId = t.Id,
//            BonusType = t.ReferralBonusType,
//            ServiceType = t.ServiceType,
//            Amount = t.BonusAmountEarned,
//            Status = t.Status,
//            CreatedAt = t.CreatedAt,
//            CreditedAt = t.BonusCreditedAt,
//            Notes = t.Notes
//        }).ToList();

//        return new GetReferralTransactionsResult
//        {
//            Transactions = transactionInfos,
//            TotalCount = transactionInfos.Count,
//            Page = request.Page,
//            PageSize = request.PageSize
//        };
//    }
//}
