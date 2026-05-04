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

    public static List<VATRemittance> ResolveBundleMonths(
        List<VATRemittance> allRemittances, DateTime today, int startMonth, int endMonth)
    {
        // startMonth sent by the client must exactly match the server-computed eligible start month.
        int eligibleStart = ResolveTargetMonth(today);
        if (startMonth != eligibleStart)
            throw new DomainException(
                $"Start month ({DateFmt.GetMonthName(startMonth)}) does not match the eligible start month ({DateFmt.GetMonthName(eligibleStart)})",
                $"ResolveBundleMonths: startMonth {startMonth} != eligible {eligibleStart}",
                ErrorCodes.InvalidOperation, StatusCodes.BadRequest);

        // Build the requested contiguous range and validate every month is NotStarted.
        var requestedRange = Enumerable.Range(startMonth, endMonth - startMonth + 1).ToList();
        var remittanceByMonth = allRemittances.ToDictionary(r => r.VatMonth);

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
