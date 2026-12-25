using MarketApp.Api.Helpers;

namespace MarketApp.Api.Tests.UnitTests;

public class SplitHelperTests
{
    [Theory]
    [InlineData(12000, 4, 1, 3000L)]
    [InlineData(12000, 4, 3, 9000L)]
    [InlineData(42000, 6, 1, 7000L)]
    public void Returns_the_proportional_cost_when_the_lot_divides_exactly(
        int lotCost, int lotQuantity, int packages, long expected)
    {
        var cost = SplitHelper.PackagesCost(lotCost, lotQuantity, packages);

        Assert.Equal(expected, cost);
    }

    [Theory]
    [InlineData(10000, 3, 1, 3333L)]
    [InlineData(1000, 7, 4, 571L)]
    public void Rounds_down_when_the_fraction_of_a_thousandth_is_below_half(
        int lotCost, int lotQuantity, int packages, long expected)
    {
        var cost = SplitHelper.PackagesCost(lotCost, lotQuantity, packages);

        Assert.Equal(expected, cost);
    }

    [Theory]
    [InlineData(10000, 3, 2, 6667L)]
    [InlineData(1000, 7, 1, 143L)]
    public void Rounds_up_when_the_fraction_of_a_thousandth_is_above_half(
        int lotCost, int lotQuantity, int packages, long expected)
    {
        var cost = SplitHelper.PackagesCost(lotCost, lotQuantity, packages);

        Assert.Equal(expected, cost);
    }

    [Theory]
    [InlineData(5, 2, 1, 3L)]
    [InlineData(1001, 2, 1, 501L)]
    [InlineData(12345, 10, 1, 1235L)]
    public void Rounds_an_exact_half_thousandth_up(
        int lotCost, int lotQuantity, int packages, long expected)
    {
        var cost = SplitHelper.PackagesCost(lotCost, lotQuantity, packages);

        Assert.Equal(expected, cost);
    }

    [Theory]
    [InlineData(12000, 4, 6, 18000L)]
    [InlineData(10000, 3, 4, 13333L)]
    [InlineData(10000, 3, 5, 16667L)]
    public void Computes_the_cost_of_more_packages_than_the_lot_contains(
        int lotCost, int lotQuantity, int packages, long expected)
    {
        var cost = SplitHelper.PackagesCost(lotCost, lotQuantity, packages);

        Assert.Equal(expected, cost);
    }

    [Theory]
    [InlineData(int.MaxValue, 1, 2, 4294967294L)]
    [InlineData(2000000000, 2, 5, 5000000000L)]
    public void Returns_a_cost_above_the_int_range_without_overflow(
        int lotCost, int lotQuantity, int packages, long expected)
    {
        var cost = SplitHelper.PackagesCost(lotCost, lotQuantity, packages);

        Assert.Equal(expected, cost);
    }
}
