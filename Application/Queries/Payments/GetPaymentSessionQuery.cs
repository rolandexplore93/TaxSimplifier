using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Enums;
using FluentValidation;
using MediatR;

namespace Application.Queries.Payments;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.Payments)]
public class GetPaymentSessionQuery : IRequest<GetPaymentSessionResult>
{
    public Guid PaymentSessionId { get; set; }
}

public class GetPaymentSessionResult
{
    public Guid Id { get; set; }
    public string PaymentReference { get; set; }
    public Guid UserId { get; set; }
    public PaymentForService PaymentForService { get; set; }
    public ServiceType ServiceType { get; set; }
    public PlanType PlanType { get; set; }
    public int? InstallmentNumber { get; set; }
    public decimal SubtotalAmount { get; set; }
    public decimal VATAmount { get; set; }
    public decimal VATRate { get; set; }
    public decimal ExpectedAmount { get; set; }
    public string? CouponCode { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal FinalAmount { get; set; }
    public string Currency { get; set; }
    public PaymentStatus PaymentStatus { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? PaidAt { get; set; }
}

public class GetPaymentSessionQueryValidator : AbstractValidator<GetPaymentSessionQuery>
{
    public GetPaymentSessionQueryValidator()
    {
        RuleFor(x => x.PaymentSessionId)
            .NotEmpty().WithMessage("Payment session ID is required");
    }
}

public class GetPaymentSessionQueryHandler : IRequestHandler<GetPaymentSessionQuery, GetPaymentSessionResult>
{
    private readonly IPaymentSessionRepository _repository;
    private readonly ICurrentUserService _currentUserService;

    public GetPaymentSessionQueryHandler(
        IPaymentSessionRepository repository,
        ICurrentUserService currentUserService)
    {
        _repository = repository;
        _currentUserService = currentUserService;
    }

    public async Task<GetPaymentSessionResult> Handle(GetPaymentSessionQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var userId = userContext?.UserId ?? throw new DomainException(
            userMessage: "Please login to perform this action",
            logMessage: "GetPaymentSession: User ID is null",
            errorCode: ErrorCodes.AuthUserNotFound,
            statusCode: StatusCodes.UnauthorizedExceptionCode);

        var paymentSession = await _repository.GetByIdAsync(request.PaymentSessionId);
        if (paymentSession == null)
        {
            throw new DomainException(
                userMessage: "Payment session not found",
                logMessage: $"PaymentSession {request.PaymentSessionId} not found",
                errorCode: ErrorCodes.PaymentSessionNotFound,
                statusCode: StatusCodes.NotFoundExceptionCode);
        }

        if (paymentSession.UserId != userId)
        {
            throw new DomainException(
                userMessage: "Unauthorized access to payment session",
                logMessage: $"User {userId} attempted to access PaymentSession {request.PaymentSessionId}",
                errorCode: ErrorCodes.UnauthorizedAccess,
                statusCode: StatusCodes.ForbiddenExceptionCode);
        }

        return new GetPaymentSessionResult
        {
            Id = paymentSession.Id,
            PaymentReference = paymentSession.PaymentReference,
            UserId = paymentSession.UserId,
            PaymentForService = paymentSession.PaymentForService,
            ServiceType = paymentSession.ServiceType,
            PlanType = paymentSession.PlanType,
            InstallmentNumber = paymentSession.InstallmentNumber,
            SubtotalAmount = paymentSession.SubtotalAmount,
            VATAmount = paymentSession.VATAmount,
            VATRate = paymentSession.VATRate,
            ExpectedAmount = paymentSession.ExpectedAmount,
            CouponCode = paymentSession.CouponCode,
            DiscountAmount = paymentSession.DiscountAmount,
            FinalAmount = paymentSession.FinalAmount,
            Currency = paymentSession.Currency,
            PaymentStatus = paymentSession.PaymentStatus,
            CreatedAt = paymentSession.CreatedAt,
            PaidAt = paymentSession.PaidAt
        };
    }
}
