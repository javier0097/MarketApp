using MarketApp.Api.Exceptions;
using System.Globalization;

namespace MarketApp.Api.Helpers;

public static class MovementDateHelper
{
    public static void ValidateNotAfterToday(DateOnly date, string field)
    {
        if (date > DateOnly.FromDateTime(DateTime.Now))
        {
            throw new FieldValidationException(field, "La fecha no puede ser posterior a hoy.");
        }
    }

    public static void ValidateNotOlderThanOneYear(DateOnly date, string field)
    {
        var earliest = DateOnly.FromDateTime(DateTime.Now).AddYears(-1);
        if (date < earliest)
        {
            throw new FieldValidationException(
                field, $"La fecha no puede ser anterior al {earliest.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture)}.");
        }
    }
}
