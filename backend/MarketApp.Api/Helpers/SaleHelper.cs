namespace MarketApp.Api.Helpers;

public static class SaleHelper
{
    private const long TenCents = 100;

    // Bs 0,10 is the smallest coin, so each line is charged rounded to it, half up, and never as zero.
    // long: the highest price times the highest quantity does not fit in an int
    public static long LineAmount(int salePrice, int quantity)
    {
        var exact = (long)salePrice * quantity;
        var rounded = (long)Math.Round(exact / (decimal)TenCents, MidpointRounding.AwayFromZero) * TenCents;
        return Math.Max(rounded, TenCents);
    }
}
