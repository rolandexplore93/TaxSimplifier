using Application.Interfaces;
using Domain.Entities;
using FluentValidation;
using MediatR;

namespace Application.Queries.Waitlists;

public class GetWaitlistByIdQuery : IRequest<GetWaitlistResult>
{
    public int Id { get; set; }
}

public class GetWaitlistResult
{
    public Waitlist? Waitlist { get; set; }
}

public class GetWaitlistByIdQueryValidator : AbstractValidator<GetWaitlistByIdQuery>
{
    public GetWaitlistByIdQueryValidator()
  {
        RuleFor(x => x.Id)
            .GreaterThan(0)
            .WithMessage("Id must be greater than 0");
    }
}

public class GetWaitlistByIdQueryHandler : IRequestHandler<GetWaitlistByIdQuery, GetWaitlistResult>
{
    private readonly IWaitlistRepository _waitlistRepository;

    public GetWaitlistByIdQueryHandler(IWaitlistRepository waitlistRepository)
    {
        _waitlistRepository = waitlistRepository;
    }

  public async Task<GetWaitlistResult> Handle(GetWaitlistByIdQuery request, CancellationToken cancellationToken)
    {
        var waitlist = await _waitlistRepository.GetByIdAsync(request.Id);
        return new GetWaitlistResult { Waitlist = waitlist };
    }
}
