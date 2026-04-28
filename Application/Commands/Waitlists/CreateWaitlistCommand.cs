using Application.Interfaces;
using Authorization.Behaviors;
using Domain.Entities;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Waitlists;

public class CreateWaitlistCommand : IRequest<bool>
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; }

    [JsonIgnore]
    public DateTime CreatedOn { get; set; } = DateTime.UtcNow;
}

public class CreateWaitlistCommandValidator : AbstractValidator<CreateWaitlistCommand>
{
    public CreateWaitlistCommandValidator()
    {
        RuleFor(x => x.Email)
            .NotEmpty()
            .EmailAddress()
            .MaximumLength(255);
    }
}

public class CreateWaitlistCommandHandler : IRequestHandler<CreateWaitlistCommand, bool>
{
    private readonly IWaitlistRepository _waitlistRepository;
    private readonly ICurrentUserService _currentUserService;

    public CreateWaitlistCommandHandler(IWaitlistRepository waitlistRepository, ICurrentUserService currentUserService)
    {
        _waitlistRepository = waitlistRepository;
        _currentUserService = currentUserService;
    }
    public async Task<bool> Handle(CreateWaitlistCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();

        var waitlist = new Waitlist
        {
            Email = request.Email,
            IPAddress = userContext?.IpAddress,
            CreatedOn = request.CreatedOn
        };
        await _waitlistRepository.CreateAsync(waitlist);
        return true;
    }
}
