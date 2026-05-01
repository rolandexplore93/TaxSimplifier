using Domain.Enums;

namespace Domain.Entities;

/// <summary>
/// Tracks the monthly VAT remittance status for a tax filing case.
/// One row per month (Jan–Dec) per TaxFilingCase, created on tax profile activation.
/// </summary>
public class VATRemittance : BaseEntity<Guid>
{
    public Guid Id { get; set; }
    public int TaxYear { get; set; }
    public Guid TaxFilingCaseId { get; set; }
    public int VatMonth { get; set; }
    public VATRemittanceStatus VATRemittanceStatus { get; set; } = VATRemittanceStatus.NotStarted;

    /// <summary>Deadline to remit VAT to FIRS — 21st of the month following VatMonth</summary>
    public DateTime RemittanceDeadline { get; set; }

    /// <summary>FMT internal processing cut-off — 14th of the month following VatMonth</summary>
    public DateTime FMTProcessingCutOff { get; set; }

    /// <summary>Warning threshold — 3 days before FMTProcessingCutOff (i.e. 11th of following month)</summary>
    public DateTime WarningThresholdDate { get; set; }

    /// <summary>ID of the user or admin who last updated this record</summary>
    public Guid? LastUpdatedBy { get; set; }
    public DateTime? UpdatedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Navigation property
    public virtual TaxFilingCase? TaxFilingCase { get; set; }

    /// <summary>Private EF Core constructor</summary>
    private VATRemittance() { }

    /// <summary>
    /// Creates a VATRemittance row for a specific month of a tax year.
    /// </summary>
    /// <param name="taxFilingCaseId">The owning tax filing case</param>
    /// <param name="taxYear">The tax year</param>
    /// <param name="vatMonth">Month number (1–12)</param>
    public VATRemittance(Guid taxFilingCaseId, int taxYear, int vatMonth)
    {
        Id = Guid.NewGuid();
        TaxFilingCaseId = taxFilingCaseId;
        TaxYear = taxYear;
        VatMonth = vatMonth;
        VATRemittanceStatus = VATRemittanceStatus.NotStarted;
        CreatedAt = DateTime.UtcNow;

        // Dates are relative to the month following VatMonth
        var followingMonth = vatMonth == 12
            ? new DateTime(taxYear + 1, 1, 1)
            : new DateTime(taxYear, vatMonth + 1, 1);

        RemittanceDeadline = new DateTime(followingMonth.Year, followingMonth.Month, 21);
        FMTProcessingCutOff = new DateTime(followingMonth.Year, followingMonth.Month, 14);
        WarningThresholdDate = FMTProcessingCutOff.AddDays(-3); // 11th
    }
}
