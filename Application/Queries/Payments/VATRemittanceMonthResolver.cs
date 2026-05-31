using Application.Exceptions;
using Domain.Entities;
using Domain.Enums;

namespace Application.Queries.Payments;

public static class VATRemittanceMonthResolver
{
    private static readonly System.Globalization.DateTimeFormatInfo DateFmt = System.Globalization.CultureInfo.InvariantCulture.DateTimeFormat;

    /// <summary>
    /// Derives the actionable month from today using the 14th day cut-off rule.
    /// </summary>
    public static int ResolveTargetMonth(DateTime today)
    {
        int month = today.Day <= 14 ? today.Month - 1 : today.Month;
        return month == 0 ? 1 : month; // January edge case
    }

    public static List<VATRemittance> ResolveSingleMonth(
        List<VATRemittance> allRemittances, DateTime today, int selectedMonth)
    {
        // Selected month must be within the allowed window.
        int eligibleMonth = ResolveTargetMonth(today);
        if (selectedMonth != eligibleMonth)
            throw new DomainException(
                $"The selected month ({DateFmt.GetMonthName(selectedMonth)}) is not the expected eligible month.",
                $"ResolveSingleMonth: user sent a manipulated month {selectedMonth}, eligible is {eligibleMonth}",
                ErrorCodes.InvalidOperation, StatusCodes.BadRequest);

        var target = allRemittances.FirstOrDefault(r =>  r.VatMonth == selectedMonth && r.VATRemittanceStatus == VATRemittanceStatus.NotStarted);
        if (target == null)
            throw new DomainException(
                $"{DateFmt.GetMonthName(selectedMonth)} has already been filed or is not available",
                $"ResolveSingleMonth: month {selectedMonth} not found or already filed",
                ErrorCodes.InvalidOperation, StatusCodes.BadRequest);

        return new List<VATRemittance> { target };
    }

    /// <summary>
    /// Finds the first non-overdue, NotStarted month at or after <paramref name="fromMonth"/>.
    /// Used by the pricing query to skip past already-paid months when computing the bundle start.
    /// </summary>
    public static int ResolveFirstAvailableBundleMonth(List<VATRemittance> allRemittances, DateTime today, int fromMonth)
    {
        var first = allRemittances
            .Where(r => r.VatMonth >= fromMonth
                     && r.VATRemittanceStatus == VATRemittanceStatus.NotStarted
                     && today <= r.FMTProcessingCutOff)
            .OrderBy(r => r.VatMonth)
            .FirstOrDefault();

        // If nothing found, return a value > 12 so the caller can detect no bundle is possible
        return first?.VatMonth ?? 13;
    }

    public static List<VATRemittance> ResolveBundleMonths(
        List<VATRemittance> allRemittances, DateTime today, int startMonth, int endMonth, int? serverEligibleStart = null)
    {
        // startMonth must not be earlier than the server-computed eligible start (prevents back-dating).
        // It may be LATER than eligibleStart if earlier months in the window were already paid.
        int eligibleStart = serverEligibleStart ?? ResolveTargetMonth(today);
        if (startMonth < eligibleStart)
            throw new DomainException(
                $"Start month ({DateFmt.GetMonthName(startMonth)}) is earlier than the allowed start month ({DateFmt.GetMonthName(eligibleStart)})",
                $"ResolveBundleMonths: startMonth {startMonth} < eligible {eligibleStart}",
                ErrorCodes.InvalidOperation, StatusCodes.BadRequest);

        // Every month between eligibleStart and startMonth-1 must already be filed (not NotStarted),
        // so the caller is not skipping payable months.
        var remittanceByMonth = allRemittances.ToDictionary(r => r.VatMonth);
        var illegallySkipped = Enumerable.Range(eligibleStart, startMonth - eligibleStart)
            .Where(m => remittanceByMonth.TryGetValue(m, out var r)
                     && r.VATRemittanceStatus == VATRemittanceStatus.NotStarted
                     && today <= r.FMTProcessingCutOff)
            .ToList();

        if (illegallySkipped.Count > 0)
            throw new DomainException(
                $"Month(s) {string.Join(", ", illegallySkipped.Select(m => DateFmt.GetMonthName(m)))} must be included in the bundle or paid separately first",
                $"ResolveBundleMonths: caller skipped payable months: {string.Join(",", illegallySkipped)}",
                ErrorCodes.InvalidOperation, StatusCodes.BadRequest);

        // Build the requested contiguous range and validate every month is NotStarted.
        var requestedRange = Enumerable.Range(startMonth, endMonth - startMonth + 1).ToList();

        var unavailable = requestedRange
            .Where(m => !remittanceByMonth.TryGetValue(m, out var r) || r.VATRemittanceStatus != VATRemittanceStatus.NotStarted)
            .ToList();

        if (unavailable.Count > 0)
            throw new DomainException(
                $"Month(s) {string.Join(", ", unavailable.Select(m => DateFmt.GetMonthName(m)))} have already been filed or are not available",
                $"ResolveBundleMonths: unavailable months in range [{startMonth}-{endMonth}]: {string.Join(",", unavailable)}",
                ErrorCodes.InvalidOperation, StatusCodes.BadRequest);

        return requestedRange.Select(m => remittanceByMonth[m]).ToList();
    }

    public static List<VATRemittance> ResolveOverdueMonths(
        List<VATRemittance> allRemittances, DateTime today, List<int> requestedMonths)
    {
        var overdueSet = allRemittances
            .Where(r => r.VATRemittanceStatus == VATRemittanceStatus.NotStarted && today > r.FMTProcessingCutOff)
            .ToDictionary(r => r.VatMonth);

        var invalid = requestedMonths.Distinct()
            .Where(m => !overdueSet.ContainsKey(m))
            .ToList();

        if (invalid.Count > 0)
            throw new DomainException(
                $"Month(s) {string.Join(", ", invalid)} are not overdue or have already been filed",
                $"ResolveOverdueMonths: invalid months {string.Join(",", invalid)}",
                ErrorCodes.ValidationFailed, StatusCodes.BadRequest);

        return requestedMonths.Distinct()
            .Select(m => overdueSet[m])
            .OrderBy(r => r.VatMonth)
            .ToList();
    }

    public static string GetPlanTitle(VATRemittancePaymentType paymentType, List<VATRemittance> months) =>
        paymentType switch
        {
            VATRemittancePaymentType.Single =>
                $"VAT Remittance Single Plan — {DateFmt.GetMonthName(months[0].VatMonth)} {months[0].TaxYear}",
            VATRemittancePaymentType.Bundle =>
                $"VAT Remittance Bundle Plan — {DateFmt.GetMonthName(months[0].VatMonth)} to " +
                $"{DateFmt.GetMonthName(months[^1].VatMonth)} {months[0].TaxYear}",
            VATRemittancePaymentType.Overdue =>
                $"VAT Remittance Overdue Plan — {months.Count} month{(months.Count > 1 ? "s" : "")} ({months[0].TaxYear})",
            _ => "VAT Remittance"
        };

    public static VATRemittanceMonthPricingInfo ToMonthInfo(VATRemittance r, bool isOverdue) =>
        new()
        {
            Month     = r.VatMonth,
            MonthName = DateFmt.GetMonthName(r.VatMonth),
            TaxYear   = r.TaxYear,
            Status    = r.VATRemittanceStatus,
            IsOverdue = isOverdue
        };
}
