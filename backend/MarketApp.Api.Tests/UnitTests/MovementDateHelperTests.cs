using MarketApp.Api.Exceptions;
using MarketApp.Api.Helpers;

namespace MarketApp.Api.Tests.UnitTests;

public class MovementDateHelperTests
{
    private const string Field = "MovementDate";

    // A second field name, to show the helper reports the field it receives and not a fixed one.
    private const string OtherField = "SaleDate";

    private const string FutureDateMessage = "La fecha no puede ser posterior a hoy.";

    // ---------- ValidateNotAfterToday ----------

    [Fact]
    public void Accepts_today()
    {
        var exception = Record.Exception(() => MovementDateHelper.ValidateNotAfterToday(Today(), Field));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(-365)]
    public void Accepts_a_date_before_today(int daysFromToday)
    {
        var exception = Record.Exception(
            () => MovementDateHelper.ValidateNotAfterToday(Today().AddDays(daysFromToday), Field));

        Assert.Null(exception);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(365)]
    public void Rejects_a_date_after_today(int daysFromToday)
    {
        var exception = Assert.Throws<FieldValidationException>(
            () => MovementDateHelper.ValidateNotAfterToday(Today().AddDays(daysFromToday), Field));

        Assert.Equal(Field, exception.Field);
        Assert.Equal(FutureDateMessage, exception.Message);
    }

    [Fact]
    public void Reports_the_given_field_when_a_date_is_after_today()
    {
        var exception = Assert.Throws<FieldValidationException>(
            () => MovementDateHelper.ValidateNotAfterToday(Today().AddDays(1), OtherField));

        Assert.Equal(OtherField, exception.Field);
    }

    // ---------- ValidateNotOlderThanOneYear ----------

    [Fact]
    public void Accepts_a_date_exactly_one_year_before_today()
    {
        var exception = Record.Exception(
            () => MovementDateHelper.ValidateNotOlderThanOneYear(Today().AddYears(-1), Field));

        Assert.Null(exception);
    }

    [Fact]
    public void Rejects_a_date_more_than_one_year_before_today()
    {
        var oneYearAgo = Today().AddYears(-1);

        var exception = Assert.Throws<FieldValidationException>(
            () => MovementDateHelper.ValidateNotOlderThanOneYear(oneYearAgo.AddDays(-1), Field));

        Assert.Equal(Field, exception.Field);
        Assert.Equal($"La fecha no puede ser anterior al {oneYearAgo:dd'/'MM'/'yyyy}.", exception.Message);
    }

    [Fact]
    public void Accepts_today_when_checking_the_one_year_limit()
    {
        var exception = Record.Exception(
            () => MovementDateHelper.ValidateNotOlderThanOneYear(Today(), Field));

        Assert.Null(exception);
    }

    [Fact]
    public void Reports_the_given_field_when_a_date_is_older_than_one_year()
    {
        var exception = Assert.Throws<FieldValidationException>(
            () => MovementDateHelper.ValidateNotOlderThanOneYear(Today().AddYears(-2), OtherField));

        Assert.Equal(OtherField, exception.Field);
    }

    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.Now);
}
