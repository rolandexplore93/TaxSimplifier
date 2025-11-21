using Application.Interfaces;
using Domain.Entities;
using MediatR;

namespace Application.Commands.Waitlists;

public class CreateWaitlistCommand : IRequest<int>
{
    public string Email { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.Now;
}

public class CreateWaitlistCommandHandler : IRequestHandler<CreateWaitlistCommand, int>
{
    private readonly IWaitlistRepository _waitlistRepository;
    public CreateWaitlistCommandHandler(IWaitlistRepository waitlistRepository)
    {
        _waitlistRepository = waitlistRepository;
    }
    public async Task<int> Handle(CreateWaitlistCommand request, CancellationToken cancellationToken)
    {
        var waitlist = new Waitlist
        {
            Email = request.Email,
            CreatedAt = request.CreatedAt
        };
        var response = await _waitlistRepository.CreateAsync(waitlist);
        return response.Id;
    }
}
