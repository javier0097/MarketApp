using MarketApp.Api.Helpers;

namespace MarketApp.Api.Tests.UnitTests;

// Amounts in thousandths of a boliviano: 100 is Bs 0,10, the smallest coin.
// Rule: price x quantity, rounded once to a multiple of 100 (a remainder of 50 or more
// goes up), and never less than 100. Price and quantity are always greater than zero.
public class SaleHelperTests
{
    // ---------- LineAmount ----------

    [Theory]
    [InlineData(12500, 1, 12500L)]
    [InlineData(12500, 2, 25000L)]
    [InlineData(500, 7, 3500L)]
    public void Returns_the_price_times_the_quantity_when_it_is_already_a_multiple_of_ten_cents(
        int salePrice, int quantity, long expected)
    {
        var amount = SaleHelper.LineAmount(salePrice, quantity);

        Assert.Equal(expected, amount);
    }

    [Theory]
    [InlineData(1201, 1, 1200L)]
    [InlineData(1249, 1, 1200L)]
    [InlineData(1240, 3, 3700L)]
    public void Rounds_down_when_less_than_five_cents_remain_above_a_multiple_of_ten_cents(
        int salePrice, int quantity, long expected)
    {
        var amount = SaleHelper.LineAmount(salePrice, quantity);

        Assert.Equal(expected, amount);
    }

    [Theory]
    [InlineData(1250, 3, 3800L)]
    [InlineData(1050, 1, 1100L)]
    [InlineData(850, 3, 2600L)]
    public void Rounds_up_when_exactly_five_cents_remain_above_a_multiple_of_ten_cents(
        int salePrice, int quantity, long expected)
    {
        var amount = SaleHelper.LineAmount(salePrice, quantity);

        Assert.Equal(expected, amount);
    }

    [Theory]
    [InlineData(1251, 1, 1300L)]
    [InlineData(1299, 1, 1300L)]
    [InlineData(1260, 3, 3800L)]
    public void Rounds_up_when_more_than_five_cents_remain_above_a_multiple_of_ten_cents(
        int salePrice, int quantity, long expected)
    {
        var amount = SaleHelper.LineAmount(salePrice, quantity);

        Assert.Equal(expected, amount);
    }

    // Bs 1,245 rounded once gives Bs 1,20. Rounding first to the cent (Bs 1,25)
    // and then to ten cents would give Bs 1,30.
    [Theory]
    [InlineData(1245, 1, 1200L)]
    [InlineData(415, 3, 1200L)]
    public void Rounds_the_exact_amount_once_and_not_first_to_the_cent(
        int salePrice, int quantity, long expected)
    {
        var amount = SaleHelper.LineAmount(salePrice, quantity);

        Assert.Equal(expected, amount);
    }

    // 1249 x 4 = 4996 -> 5000; rounding the price first would give 1200 x 4 = 4800.
    // 1025 x 2 = 2050 -> 2100; rounding the price first would give 1000 x 2 = 2000.
    [Theory]
    [InlineData(1249, 4, 5000L)]
    [InlineData(1025, 2, 2100L)]
    public void Multiplies_the_price_by_the_quantity_before_rounding(
        int salePrice, int quantity, long expected)
    {
        var amount = SaleHelper.LineAmount(salePrice, quantity);

        Assert.Equal(expected, amount);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(42, 1)]
    [InlineData(49, 1)]
    [InlineData(24, 2)]
    public void Returns_ten_cents_when_the_amount_would_round_to_zero(int salePrice, int quantity)
    {
        var amount = SaleHelper.LineAmount(salePrice, quantity);

        Assert.Equal(100L, amount);
    }

    [Theory]
    [InlineData(int.MaxValue, 2, 4294967300L)]
    [InlineData(int.MaxValue, 50, 107374182400L)]
    [InlineData(int.MaxValue, int.MaxValue, 4611686014132420600L)]
    public void Computes_amounts_beyond_the_int_range_without_overflowing(
        int salePrice, int quantity, long expected)
    {
        var amount = SaleHelper.LineAmount(salePrice, quantity);

        Assert.Equal(expected, amount);
    }
}
