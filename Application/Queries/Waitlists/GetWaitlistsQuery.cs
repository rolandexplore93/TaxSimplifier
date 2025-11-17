using Application.Interfaces;
using Domain.Entities;
using MediatR;
using System.Collections.Generic;

namespace Application.Queries.Waitlists;

// Fix: Change the response type of GetWaitlistsQuery to IEnumerable<Waitlist>
public class GetWaitlistsQuery : IRequest<IEnumerable<Waitlist>>
{
}

public class GetWaitlistsQueryHandler : IRequestHandler<GetWaitlistsQuery, IEnumerable<Waitlist>>
{
    private readonly IWaitlistRepository _waitlistRepository;

    public GetWaitlistsQueryHandler(IWaitlistRepository waitlistRepository)
    {
        _waitlistRepository = waitlistRepository;
    }
    public async Task<IEnumerable<Waitlist>> Handle(GetWaitlistsQuery request, CancellationToken cancellationToken)
    {
        var waitlists = await _waitlistRepository.GetAllAsync();
        return waitlists;
    }
}
