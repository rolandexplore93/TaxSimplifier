using Application.DTOs.Transaction;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Queries.Transactions;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.Payments, AllowOwnerAccess = true)]
public class GetTransactionsQuery : IRequest<GetTransactionsResult>
{
    [JsonIgnore]
    public Guid UserId { get; set; }
}

public class GetTransactionsResult
{
    public IReadOnlyList<TransactionHistoryItemDto> Transactions { get; set; } = new List<TransactionHistoryItemDto>();
    public int TotalCount { get; set; }
}

public class GetTransactionsQueryValidator : AbstractValidator<GetTransactionsQuery>
{
    public GetTransactionsQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty().WithMessage("User ID is required");
    }
}

public class GetTransactionsQueryHandler : IRequestHandler<GetTransactionsQuery, GetTransactionsResult>
{
    private readonly ITransactionRepository _transactionRepository;

    public GetTransactionsQueryHandler(ITransactionRepository transactionRepository)
    {
        _transactionRepository = transactionRepository;
    }

    public async Task<GetTransactionsResult> Handle(GetTransactionsQuery request, CancellationToken cancellationToken)
    {
        var transactions = await _transactionRepository.GetByUserIdAsync(request.UserId);
        var transactionList = transactions.ToList();

        var result = new GetTransactionsResult
        {
            TotalCount = transactionList.Count,
            Transactions = transactionList.Select(t => new TransactionHistoryItemDto
            {
                TransactionId = t.Id,
                TransactionDate = t.PaidAt ?? t.CreatedAt,
                Purpose = DisplayNameHelper.GetPaymentForServiceDisplayName(t.PaymentForService),
                TransactionReference = t.ProviderReference,
                Amount = t.SubtotalAmount,
                VAT = t.VATAmount,
                Discount = t.DiscountAmount,
                TotalAmount = t.FinalAmount,
                Currency = t.Currency,
                TransactionStatus = t.Status.ToString(),
                TransactionType = t.TransactionType.ToString(),
                InstallmentNumber = t.InstallmentNumber,
                CouponCode = t.CouponCode,
                // Fee and Beneficiary will be populated when refund/withdrawal features are implemented
                Fee = null,
                Beneficiary = null
            }).ToList()
        };

        return result;
    }
}
