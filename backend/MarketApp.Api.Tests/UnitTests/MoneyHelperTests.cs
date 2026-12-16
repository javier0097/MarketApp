using MarketApp.Api.Helpers;

namespace MarketApp.Api.Tests.UnitTests;

public class MoneyHelperTests
{
    // ---------- Format ----------

    [Fact]
    public void Shows_two_decimals_when_the_third_decimal_is_zero()
    {
        var text = MoneyHelper.Format(12340);

        Assert.Equal("Bs 12,34", text);
    }

    [Fact]
    public void Keeps_the_trailing_zero_of_the_cents()
    {
        var text = MoneyHelper.Format(12500);

        Assert.Equal("Bs 12,50", text);
    }

    [Theory]
    [InlineData(12345, "Bs 12,345")]
    [InlineData(12005, "Bs 12,005")]
    public void Shows_three_decimals_when_the_third_decimal_is_not_zero(long thousandths, string expected)
    {
        var text = MoneyHelper.Format(thousandths);

        Assert.Equal(expected, text);
    }

    [Fact]
    public void Formats_zero()
    {
        var text = MoneyHelper.Format(0);

        Assert.Equal("Bs 0,00", text);
    }

    [Theory]
    [InlineData(100, "Bs 0,10")]
    [InlineData(42, "Bs 0,042")]
    public void Shows_a_leading_zero_for_amounts_below_one_boliviano(long thousandths, string expected)
    {
        var text = MoneyHelper.Format(thousandths);

        Assert.Equal(expected, text);
    }

    [Fact]
    public void Does_not_add_a_thousands_separator_below_one_thousand()
    {
        var text = MoneyHelper.Format(999990);

        Assert.Equal("Bs 999,99", text);
    }

    [Theory]
    [InlineData(1234560, "Bs 1.234,56")]
    [InlineData(1234567890, "Bs 1.234.567,89")]
    public void Adds_a_dot_between_every_group_of_three_digits(long thousandths, string expected)
    {
        var text = MoneyHelper.Format(thousandths);

        Assert.Equal(expected, text);
    }
}
