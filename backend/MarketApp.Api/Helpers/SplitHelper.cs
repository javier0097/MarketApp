namespace MarketApp.Api.Helpers;

public static class SplitHelper
{
    public static long PackagesCost(int lotCost, int lotQuantity, int packages) =>
        (long)Math.Round((decimal)lotCost * packages / lotQuantity, MidpointRounding.AwayFromZero);
}
