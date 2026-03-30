using Application.Interfaces;
using Authorization.Behaviors;
using Authorization.Attributes;
using Authorization.Models;
using Domain.Entities;
using FluentValidation;
using MediatR;
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Application.Commands.Waitlists;

/// <summary>
/// Command to bulk add waitlist entries
/// This class now serves as BOTH the DTO and Command (eliminating CreateBulkWaitlistRequest duplication)
/// </summary>
[Authorize(AuthorizationMethod.Write, AuthorizationResource.Waitlists)]
public class CreateBulkWaitlistCommand : IRequest<CreateBulkWaitlistResult>
{
    [Required]
    [MinLength(1, ErrorMessage = "At least one waitlist entry is required")]
    [MaxLength(1000, ErrorMessage = "Cannot process more than 1000 entries at once")]
    public List<WaitlistEntry> Entries { get; set; } = new();
}

public class WaitlistEntry
{
    [Required]
    [EmailAddress]
    [MaxLength(255)]
    public string Email { get; set; }
    public string? IPAddress { get; set; }
    public DateTime? CreatedOn { get; set; }
}

public class CreateBulkWaitlistResult
{
    public int TotalCount { get; set; }
    public int SuccessCount { get; set; }
    public int FailedCount { get; set; }
    public List<string> FailedEmails { get; set; } = new();
    public List<string> Errors { get; set; } = new();
}

public class CreateBulkWaitlistCommandValidator : AbstractValidator<CreateBulkWaitlistCommand>
{
    public CreateBulkWaitlistCommandValidator()
    {
        RuleFor(x => x.Entries)
         .NotEmpty()
         .WithMessage("At least one waitlist entry is required");

        RuleFor(x => x.Entries)
        .Must(entries => entries.Count <= 1000)
        .WithMessage("Cannot process more than 1000 entries at once");

        RuleForEach(x => x.Entries)
        .SetValidator(new WaitlistEntryValidator());
    }
}

public class WaitlistEntryValidator : AbstractValidator<WaitlistEntry>
{
    public WaitlistEntryValidator()
    {
        RuleFor(x => x.Email)
          .NotEmpty()
          .EmailAddress()
          .MaximumLength(255);
    }
}

public class CreateBulkWaitlistCommandHandler : IRequestHandler<CreateBulkWaitlistCommand, CreateBulkWaitlistResult>
{
    private readonly IWaitlistRepository _waitlistRepository;
    private readonly ICurrentUserService _currentUserService;

    public CreateBulkWaitlistCommandHandler(IWaitlistRepository waitlistRepository, ICurrentUserService currentUserService)
    {
        _waitlistRepository = waitlistRepository;
        _currentUserService = currentUserService;
    }

    public async Task<CreateBulkWaitlistResult> Handle(CreateBulkWaitlistCommand request, CancellationToken cancellationToken)
    {
        var result = new CreateBulkWaitlistResult
        {
            TotalCount = request.Entries.Count
        };

        var waitlists = new List<Waitlist>();
        var duplicateEmails = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        var ipAddress = userContext?.IpAddress;

        foreach (var entry in request.Entries)
        {
            try
            {
                // Check for duplicates within the batch
                if (!duplicateEmails.Add(entry.Email))
                {
                    result.FailedEmails.Add(entry.Email);
                    result.Errors.Add($"Duplicate email in batch: {entry.Email}");
                    continue;
                }

                var waitlist = new Waitlist
                {
                    Email = entry.Email.Trim().ToLowerInvariant(),
                    IPAddress = string.IsNullOrWhiteSpace(entry.IPAddress) ? ipAddress : entry.IPAddress,
                    CreatedOn = entry.CreatedOn ?? DateTime.UtcNow
                };

                waitlists.Add(waitlist);
            }
            catch (Exception ex)
            {
                result.FailedEmails.Add(entry.Email);
                result.Errors.Add($"Error processing {entry.Email}: {ex.Message}");
            }
        }

        // Bulk insert
        if (waitlists.Any())
        {
            try
            {
                await _waitlistRepository.CreateBulkAsync(waitlists);
                result.SuccessCount = waitlists.Count;
            }
            catch (Exception ex)
            {
                // If bulk insert fails, try individual inserts to identify problematic records
                result.Errors.Add($"Bulk insert failed: {ex.Message}. Attempting individual inserts...");

                foreach (var waitlist in waitlists)
                {
                    try
                    {
                        await _waitlistRepository.CreateAsync(waitlist);
                        result.SuccessCount++;
                    }
                    catch (Exception individualEx)
                    {
                        result.FailedEmails.Add(waitlist.Email);
                        result.Errors.Add($"Failed to insert {waitlist.Email}: {individualEx.Message}");
                    }
                }
            }
        }

        result.FailedCount = result.TotalCount - result.SuccessCount;
        return result;
    }
}
