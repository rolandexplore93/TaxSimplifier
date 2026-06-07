using Application.Common.Logging;
using Application.DTOs.User;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Helpers;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Queries.Users;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TPC)]
public class GetTPCUserByIdQuery : IRequest<TPCData?>
{
    [Required]
    public Guid UserId { get; set; }
}

public class GetTPCUserByIdQueryValidator : AbstractValidator<GetTPCUserByIdQuery>
{
    public GetTPCUserByIdQueryValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");
    }
}

public class GetTPCUserByIdQueryHandler : IRequestHandler<GetTPCUserByIdQuery, TPCData?>
{
    private readonly IUserIdentityService _userIdentityService;
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IFMTClassRepository _fmtClassRepository;
    private readonly ISubscriptionRepository _subscriptionRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _loggerManager;

    public GetTPCUserByIdQueryHandler(
        IUserIdentityService userIdentityService,
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IFMTClassRepository fmtClassRepository,
        ISubscriptionRepository subscriptionRepository,
        ICurrentUserService currentUserService,
        ILoggerManager loggerManager)
    {
        _userIdentityService = userIdentityService;
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _fmtClassRepository = fmtClassRepository;
        _subscriptionRepository = subscriptionRepository;
        _currentUserService = currentUserService;
        _loggerManager = loggerManager;
    }

    public async Task<TPCData?> Handle(GetTPCUserByIdQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var requesterId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetTPCUserById: requester user ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        _loggerManager.LogInfo("GetTPCUserById: requester {RequesterId} fetching TPC {UserId}", requesterId, request.UserId);

        var user = await _userIdentityService.GetUserByIdAsync(request.UserId);
        if (user is null)
        {
            throw new DomainException(
                userMessage: UserMessages.UserNotFound,
                logMessage: $"GetTPCUserById: User with ID {request.UserId} not found",
                errorCode: ErrorCodes.ResourceNotFound,
                statusCode: StatusCodes.NotFound);

        }

        var taxFilingCases = (await _taxFilingCaseRepository.GetByUserIdAsync(request.UserId)).ToList();

        var fmtClassIds = taxFilingCases.Select(c => c.FMTClassId).Distinct().ToList();
        var subscriptionIds = taxFilingCases.Select(c => c.SubscriptionId).Distinct().ToList();

        var fmtClassLookup = new Dictionary<Guid, Domain.Entities.FMTClass>();
        foreach (var id in fmtClassIds)
        {
            var item = await _fmtClassRepository.GetByIdAsync(id);
            if (item != null)
                fmtClassLookup[id] = item;
        }

        var subscriptionLookup = new Dictionary<Guid, Domain.Entities.Subscription>();
        foreach (var id in subscriptionIds)
        {
            var item = await _subscriptionRepository.GetByIdAsync(id);
            if (item != null)
                subscriptionLookup[id] = item;
        }

        return new TPCData
        {
            UserId = user.UserId,
            Fullname = $"{user.FirstName} {user.LastName}".Trim(),
            Email = user.Email,
            Phone = user.PhoneNumber,
            TaxProfilesCount = taxFilingCases.Count,
            AccountStatus = user.EmailConfirmed && user.IsPasswordSet,
            MemberSince = user.MemberSince,
            TaxProfiles = taxFilingCases
                .OrderByDescending(c => c.UpdatedAt ?? c.CreatedAt)
                .Select(c => new TPCTaxProfileSummary
                {
                    TaxProfileId = c.Id,
                    TaxInternalReferenceNo = c.InternalReferenceNo,
                    TaxCategory = fmtClassLookup.TryGetValue(c.FMTClassId, out var fmtClass)
                        ? fmtClass.TaxCategoryName
                        : "Unknown",
                    SubscriptionStatus = subscriptionLookup.TryGetValue(c.SubscriptionId, out var subscription)
                        ? DisplayNameHelper.GetSubscriptionStatusDisplayName(subscription.SubscriptionStatus)
                        : "Unknown",
                    TaxYear = c.TaxYear,
                    BusinessName = string.IsNullOrWhiteSpace(c.BusinessName) ? "N/A" : c.BusinessName,
                    TaxFilingStatus = DisplayNameHelper.GetTaxFilingStatusDisplayName(c.TaxFilingStatus)
                })
                .ToList()
        };
    }
}
