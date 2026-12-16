using System.Globalization;

namespace MarketApp.Api.Helpers;

public static class MoneyHelper
{
    private static readonly NumberFormatInfo BolivianNumbers = new()
    {
        NumberDecimalSeparator = ",",
        NumberGroupSeparator = ".",
    };

    // Same format as the frontend: a third decimal only when it is not zero, "Bs 1.234,50", "Bs 0,042"
    public static string Format(long thousandths)
    {
        var pattern = thousandths % 10 == 0 ? "#,##0.00" : "#,##0.000";
        return $"Bs {(thousandths / 1000m).ToString(pattern, BolivianNumbers)}";
    }
}
