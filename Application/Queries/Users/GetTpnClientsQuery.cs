using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using MediatR;

namespace Application.Queries.Users;

[Authorize(AuthorizationMethod.Read, AuthorizationResource.TPC)]
public class GetTpnClientsQuery : IRequest<GetTpnClientsResult>
{
    public int Page { get; set; } = 1;
}

public class GetTpnClientsResult
{
    public IReadOnlyList<TpnClientItem> Clients { get; set; } = [];
    public int Page { get; set; }
    public int PageSize { get; set; }
    public int TotalCount { get; set; }
}

public class TpnClientItem
{
    public Guid UserId { get; set; }
    public string TaxPayer { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string? Phone { get; set; }
    public int TaxProfilesCount { get; set; }
    public bool Status { get; set; }
}

public class GetTpnClientsQueryHandler : IRequestHandler<GetTpnClientsQuery, GetTpnClientsResult>
{
    private const int PageSize = 50;

    private readonly IUserIdentityService _identityService;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;

    public GetTpnClientsQueryHandler(
        IUserIdentityService identityService,
        ICurrentUserService currentUserService,
        ILoggerManager logger)
    {
        _identityService = identityService;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<GetTpnClientsResult> Handle(GetTpnClientsQuery request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var tpnUserId = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "GetTpnClients: requester user ID is null",
            errorCode: ErrorCodes.ResourceNotFound,
            statusCode: StatusCodes.Unauthorized);

        var page = request.Page < 1 ? 1 : request.Page;

        _logger.LogInfo("GetTpnClients: TPN {TpnId} requesting clients page {Page}", tpnUserId, page);

        var (clients, totalCount) = await _identityService.GetTpcClientsByTpnAsync(tpnUserId, page, PageSize);

        return new GetTpnClientsResult
        {
            Clients = clients,
            Page = page,
            PageSize = PageSize,
            TotalCount = totalCount
        };
    }
}
