using Application.Common.Logging;
using Application.Exceptions;
using Application.Interfaces;
using Authorization.Attributes;
using Authorization.Behaviors;
using Authorization.Models;
using Domain.Entities;
using MediatR;

namespace Application.Commands.Admin;

/// <summary>
/// System-wide backfill: ensures every TaxFilingCase has 12 VATRemittance rows (Jan–Dec)
/// for its TaxYear. Idempotent — skips months that already exist.
/// </summary>
[Authorize(AuthorizationMethod.Update, AuthorizationResource.FeatureEntitlements)]
public class BackfillVATRemittanceCommand : IRequest<BackfillVATRemittanceResult>
{
}

public class BackfillVATRemittanceResult
{
    public int TaxProfilesProcessed { get; set; }
    public int TaxProfilesSkipped { get; set; }
    public int RowsCreated { get; set; }
    public int RowsSkipped { get; set; }
    public List<string> Warnings { get; set; } = new();
}

public class BackfillVATRemittanceCommandHandler : IRequestHandler<BackfillVATRemittanceCommand, BackfillVATRemittanceResult>
{
    private readonly ITaxFilingCaseRepository _taxFilingCaseRepository;
    private readonly IVATRemittanceRepository _vatRemittanceRepository;
    private readonly ICurrentUserService _currentUserService;
    private readonly ILoggerManager _logger;

    public BackfillVATRemittanceCommandHandler(
        ITaxFilingCaseRepository taxFilingCaseRepository,
        IVATRemittanceRepository vatRemittanceRepository,
        ICurrentUserService currentUserService,
        ILoggerManager logger)
    {
        _taxFilingCaseRepository = taxFilingCaseRepository;
        _vatRemittanceRepository = vatRemittanceRepository;
        _currentUserService = currentUserService;
        _logger = logger;
    }

    public async Task<BackfillVATRemittanceResult> Handle(BackfillVATRemittanceCommand request, CancellationToken cancellationToken)
    {
        var userContext = await _currentUserService.GetCurrentUserContextAsync();
        _ = userContext?.UserId ?? throw new DomainException(
            userMessage: UserMessages.Unauthenticated,
            logMessage: "BackfillVATRemittance: User ID is null",
            errorCode: ErrorCodes.UnauthorizedAccess,
            statusCode: StatusCodes.Unauthorized);

        var result = new BackfillVATRemittanceResult();

        var allCases = await _taxFilingCaseRepository.GetAllCasesAsync();

        _logger.LogInfo("BackfillVATRemittance: Processing {Count} tax filing cases", allCases.Count());

        foreach (var taxFilingCase in allCases)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var rowsCreated = await BackfillForCaseAsync(taxFilingCase.Id, taxFilingCase.TaxYear, cancellationToken);
                result.RowsCreated += rowsCreated;
                result.RowsSkipped += 12 - rowsCreated;
                result.TaxProfilesProcessed++;
            }
            catch (Exception ex)
            {
                result.TaxProfilesSkipped++;
                var warning = $"TaxFilingCase {taxFilingCase.Id} (Year {taxFilingCase.TaxYear}): {ex.Message}";
                result.Warnings.Add(warning);
                _logger.LogWarning("BackfillVATRemittance skipped: {Warning}", warning);
            }
        }

        _logger.LogInfo("BackfillVATRemittance completed: {Processed} profiles processed, {Skipped} skipped, {RowsCreated} rows created, {RowsSkipped} rows already existed",
            result.TaxProfilesProcessed, result.TaxProfilesSkipped, result.RowsCreated, result.RowsSkipped);

        return result;
    }

    private async Task<int> BackfillForCaseAsync(Guid taxFilingCaseId, int taxYear, CancellationToken cancellationToken)
    {
        var existing = await _vatRemittanceRepository.GetByTaxFilingCaseAndYearAsync(taxFilingCaseId, taxYear, cancellationToken);
        var existingMonths = existing.Select(r => r.VatMonth).ToHashSet();

        var toCreate = Enumerable.Range(1, 12)
            .Where(month => !existingMonths.Contains(month))
            .Select(month => new VATRemittance(taxFilingCaseId, taxYear, month))
            .ToList();

        if (toCreate.Count > 0)
            await _vatRemittanceRepository.CreateBulkAsync(toCreate);

        return toCreate.Count;
    }
}
