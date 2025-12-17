using Application.Interfaces;
using Application.Services.Identity;
using Domain.Entities;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Waitlists;

/// <summary>
/// Command to join the waitlist
/// This class now serves as BOTH the DTO and Command (eliminating CreateWaitlistRequest duplication)
/// </summary>
// Public endpoint - no authorization required (anyone can join waitlist)
public class CreateWaitlistCommand : IRequest<bool>
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; }

    [JsonIgnore] // Set by middleware
    public string IPAddress { get; set; }

    [JsonIgnore] // Set automatically
    public DateTime CreatedOn { get; set; } = DateTime.Now;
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
    private readonly IUserIpAccessor _userIpAccessor;

    public CreateWaitlistCommandHandler(IWaitlistRepository waitlistRepository, IUserIpAccessor userIpAccessor)
    {
        _waitlistRepository = waitlistRepository;
        _userIpAccessor = userIpAccessor;
    }
    public async Task<bool> Handle(CreateWaitlistCommand request, CancellationToken cancellationToken)
    {
        var ipAddress = _userIpAccessor.GetUserIp();

        var waitlist = new Waitlist
        {
            Email = request.Email,
            IPAddress = ipAddress,
            CreatedOn = request.CreatedOn
        };
        await _waitlistRepository.CreateAsync(waitlist);
        return true;
    }
}
