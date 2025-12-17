using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Models;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;

namespace Application.Commands.Referrals;

/// <summary>
/// Command to manually credit bonus to a user (Admin operation)
/// This class now serves as BOTH the DTO and Command (eliminating ManualCreditBonusRequest duplication)
/// </summary>
[Authorize(AuthorizationMethod.Write, AuthorizationResource.Referrals)]
public class ManualCreditBonusCommand : IRequest<ManualCreditBonusResult>
{
    [Required]
    public Guid UserId { get; set; }

    [Required]
    [Range(0.01, double.MaxValue, ErrorMessage = "Amount must be greater than zero")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "Notes are required for manual credits")]
    [MaxLength(500, ErrorMessage = "Notes cannot exceed 500 characters")]
    public string Notes { get; set; } = string.Empty;
}

public class ManualCreditBonusResult
{
    public bool Success { get; set; }
    public Guid? TransactionId { get; set; }
    public string Message { get; set; } = string.Empty;
    public IEnumerable<string> Errors { get; set; } = new List<string>();
}

public class ManualCreditBonusCommandValidator : AbstractValidator<ManualCreditBonusCommand>
{
    public ManualCreditBonusCommandValidator()
    {
        RuleFor(x => x.UserId)
            .NotEmpty()
            .WithMessage("User ID is required");

        RuleFor(x => x.Amount)
            .GreaterThan(0)
            .WithMessage("Amount must be greater than zero");

        RuleFor(x => x.Notes)
            .NotEmpty()
            .WithMessage("Notes are required for manual credits")
            .MaximumLength(500)
            .WithMessage("Notes cannot exceed 500 characters");
    }
}

public class ManualCreditBonusCommandHandler : IRequestHandler<ManualCreditBonusCommand, ManualCreditBonusResult>
{
    private readonly IReferralService _referralService;

    public ManualCreditBonusCommandHandler(IReferralService referralService)
    {
        _referralService = referralService;
    }

    public async Task<ManualCreditBonusResult> Handle(ManualCreditBonusCommand request, CancellationToken cancellationToken)
    {
        try
        {
            var transaction = await _referralService.ManualCreditBonusAsync(
                request.UserId,
                request.Amount,
                request.Notes);

            return new ManualCreditBonusResult
            {
                Success = true,
                TransactionId = transaction.Id,
                Message = $"Successfully credited {request.Amount:C} to user account"
            };
        }
        catch (Exception ex)
        {
            return new ManualCreditBonusResult
            {
                Success = false,
                Message = "Failed to credit bonus",
                Errors = new[] { ex.Message }
            };
        }
    }
}
