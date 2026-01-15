using Domain.Enums;

namespace Domain.Helpers;

public static class TaxReturnsPackageGroup
{
    public static string GetGroup(TaxReturnsPackageKey key)
    {
        return GetGroup((int)key);
    }

    public static string GetGroup(int pk)
    {
        if (pk >= 1000 && pk < 2000) return "PIT_INDIVIDUAL";
        if (pk >= 2000 && pk < 3000) return "PIT_BUSINESS";
        if (pk >= 3000 && pk < 6000) return "CIT_COMPANY";
        return "UNKNOWN";
    }
}
