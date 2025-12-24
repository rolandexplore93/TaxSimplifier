using Application.Interfaces;
using FluentValidation;
using MediatR;
using System.Text.Json.Serialization;

namespace Application.Commands.Referrals;

/// <summary>
/// Command to credit activation bonus to referrer when referee activates account
/// </summary>
public class CreditActivationBonusCommand : IRequest<CreditBonusResult>
{
    public Guid RefereeId { get; set; }
    [JsonIgnore]
    public string? IpAddress { get; set; }
}

public class CreditBonusResult
{
    public bool Success { get; set; }
    public decimal Amount { get; set; }
    public string Message { get; set; } = string.Empty;
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class CreditActivationBonusCommandValidator : AbstractValidator<CreditActivationBonusCommand>
{
    public CreditActivationBonusCommandValidator()
    {
        RuleFor(x => x.RefereeId)
            .NotEmpty()
            .WithMessage("Referee ID is required");
    }
}

public class CreditActivationBonusCommandHandler : IRequestHandler<CreditActivationBonusCommand, CreditBonusResult>
{
    private readonly IReferralService _referralService;

    public CreditActivationBonusCommandHandler(IReferralService referralService)
    {
        _referralService = referralService;
    }

    public async Task<CreditBonusResult> Handle(CreditActivationBonusCommand request, CancellationToken cancellationToken)
    {
        try
        {
            await _referralService.CreditActivationBonusAsync(request.RefereeId);

            return new CreditBonusResult
            {
                Success = true,
                Message = "Activation bonus credited successfully"
            };
        }
        catch (InvalidOperationException ex)
        {
            return new CreditBonusResult
            {
                Success = false,
                Message = ex.Message
            };
        }
        catch (Exception ex)
        {
            return new CreditBonusResult
            {
                Success = false,
                Message = "Failed to credit activation bonus",
                Errors = new[] { ex.Message }
            };
        }
    }
}
