using MarketApp.Api.Dtos.Requests;
using MarketApp.Api.Dtos.Responses;
using MarketApp.Api.Entities;
using MarketApp.Api.Exceptions;
using MarketApp.Api.Services;
using MarketApp.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarketApp.Api.Tests.ServiceTests;

public class OpeningBalanceServiceTests
{
    private const string FutureDateMessage = "La fecha no puede ser posterior a hoy.";
    private const int OriginalAmount = 150_000;
    private const int NewAmount = 200_500;

    private static readonly DateTime OriginalCreatedAt = new(2026, 1, 10, 8, 0, 0, DateTimeKind.Utc);
    private static readonly DateTime OriginalUpdatedAt = new(2026, 2, 20, 8, 0, 0, DateTimeKind.Utc);

    // ---------- SaveAsync ----------

    [Fact]
    public async Task Creates_the_opening_balance_of_a_day_that_has_none()
    {
        using var database = new TestDatabase();
        var today = Today();

        await SaveOpeningBalanceAsync(database, NewRequest(today, NewAmount));

        var balance = Assert.Single(await FindAllOpeningBalancesAsync(database));
        Assert.Equal(today, balance.Date);
        Assert.Equal(NewAmount, balance.Amount);
    }

    [Fact]
    public async Task Returns_the_date_and_amount_of_the_created_opening_balance()
    {
        using var database = new TestDatabase();
        var today = Today();

        var response = await SaveOpeningBalanceAsync(database, NewRequest(today, NewAmount));

        Assert.Equal(today, response.Date);
        Assert.Equal(NewAmount, response.Amount);
    }

    [Fact]
    public async Task Sets_the_creation_date_of_a_new_opening_balance_to_the_current_utc_time()
    {
        using var database = new TestDatabase();

        var before = DateTime.UtcNow;
        await SaveOpeningBalanceAsync(database, NewRequest(Today(), NewAmount));
        var after = DateTime.UtcNow;

        var balance = Assert.Single(await FindAllOpeningBalancesAsync(database));
        Assert.InRange(balance.CreatedAt, before, after);
    }

    [Fact]
    public async Task Sets_the_update_date_of_a_new_opening_balance_equal_to_its_creation_date()
    {
        using var database = new TestDatabase();

        await SaveOpeningBalanceAsync(database, NewRequest(Today(), NewAmount));

        var balance = Assert.Single(await FindAllOpeningBalancesAsync(database));
        Assert.Equal(balance.CreatedAt, balance.UpdatedAt);
    }

    [Fact]
    public async Task Creates_an_opening_balance_without_changing_the_one_of_another_day()
    {
        using var database = new TestDatabase();
        var today = Today();
        var yesterday = today.AddDays(-1);
        await SeedOpeningBalancesAsync(database, NewOpeningBalance(yesterday));

        await SaveOpeningBalanceAsync(database, NewRequest(today, NewAmount));

        var balances = await FindAllOpeningBalancesAsync(database);
        Assert.Equal(2, balances.Count);
        Assert.Equal(OriginalAmount, balances.Single(balance => balance.Date == yesterday).Amount);
        Assert.Equal(NewAmount, balances.Single(balance => balance.Date == today).Amount);
    }

    [Fact]
    public async Task Accepts_an_amount_of_zero()
    {
        using var database = new TestDatabase();

        await SaveOpeningBalanceAsync(database, NewRequest(Today(), 0));

        var balance = Assert.Single(await FindAllOpeningBalancesAsync(database));
        Assert.Equal(0, balance.Amount);
    }

    [Fact]
    public async Task Replaces_the_amount_of_a_day_that_already_has_an_opening_balance()
    {
        using var database = new TestDatabase();
        var today = Today();
        var original = NewOpeningBalance(today);
        await SeedOpeningBalancesAsync(database, original);

        await SaveOpeningBalanceAsync(database, NewRequest(today, NewAmount));

        var balance = Assert.Single(await FindAllOpeningBalancesAsync(database));
        Assert.Equal(original.Id, balance.Id);
        Assert.Equal(today, balance.Date);
        Assert.Equal(NewAmount, balance.Amount);
    }

    [Fact]
    public async Task Returns_the_date_and_new_amount_of_the_updated_opening_balance()
    {
        using var database = new TestDatabase();
        var today = Today();
        await SeedOpeningBalancesAsync(database, NewOpeningBalance(today));

        var response = await SaveOpeningBalanceAsync(database, NewRequest(today, NewAmount));

        Assert.Equal(today, response.Date);
        Assert.Equal(NewAmount, response.Amount);
    }

    [Fact]
    public async Task Keeps_the_creation_date_of_an_updated_opening_balance()
    {
        using var database = new TestDatabase();
        var today = Today();
        await SeedOpeningBalancesAsync(database, NewOpeningBalance(today));

        await SaveOpeningBalanceAsync(database, NewRequest(today, NewAmount));

        var balance = Assert.Single(await FindAllOpeningBalancesAsync(database));
        Assert.Equal(OriginalCreatedAt, balance.CreatedAt);
    }

    [Fact]
    public async Task Sets_the_update_date_of_an_updated_opening_balance_to_the_current_utc_time()
    {
        using var database = new TestDatabase();
        var today = Today();
        await SeedOpeningBalancesAsync(database, NewOpeningBalance(today));

        var before = DateTime.UtcNow;
        await SaveOpeningBalanceAsync(database, NewRequest(today, NewAmount));
        var after = DateTime.UtcNow;

        var balance = Assert.Single(await FindAllOpeningBalancesAsync(database));
        Assert.InRange(balance.UpdatedAt, before, after);
    }

    [Fact]
    public async Task Rejects_an_opening_balance_date_after_today()
    {
        using var database = new TestDatabase();

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => SaveOpeningBalanceAsync(database, NewRequest(Today().AddDays(1), NewAmount)));

        Assert.Equal("Date", exception.Field);
        Assert.Equal(FutureDateMessage, exception.Message);
    }

    // ---------- GetByDateAsync ----------

    [Fact]
    public async Task Returns_the_date_and_amount_of_the_requested_day_when_other_days_have_an_opening_balance()
    {
        using var database = new TestDatabase();
        var today = Today();
        var requestedDay = today.AddDays(-1);
        await SeedOpeningBalancesAsync(
            database,
            NewOpeningBalance(today.AddDays(-2), 100_000),
            NewOpeningBalance(requestedDay, 120_500),
            NewOpeningBalance(today, 180_000));

        var response = await GetOpeningBalanceByDateAsync(database, requestedDay);

        Assert.Equal(requestedDay, response.Date);
        Assert.Equal(120_500, response.Amount);
    }

    [Fact]
    public async Task Returns_the_date_without_an_amount_when_the_requested_day_has_no_opening_balance()
    {
        using var database = new TestDatabase();
        var today = Today();
        var requestedDay = today.AddDays(-1);
        await SeedOpeningBalancesAsync(
            database,
            NewOpeningBalance(today.AddDays(-2)),
            NewOpeningBalance(today));

        var response = await GetOpeningBalanceByDateAsync(database, requestedDay);

        Assert.Equal(requestedDay, response.Date);
        Assert.Null(response.Amount);
    }

    [Fact]
    public async Task Returns_an_amount_of_zero_when_the_opening_balance_was_recorded_as_zero()
    {
        using var database = new TestDatabase();
        var today = Today();
        await SeedOpeningBalancesAsync(database, NewOpeningBalance(today, 0));

        var response = await GetOpeningBalanceByDateAsync(database, today);

        Assert.Equal(0, response.Amount);
    }

    [Fact]
    public async Task Rejects_a_requested_date_after_today()
    {
        using var database = new TestDatabase();

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => GetOpeningBalanceByDateAsync(database, Today().AddDays(1)));

        Assert.Equal("Date", exception.Field);
        Assert.Equal(FutureDateMessage, exception.Message);
    }

    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.Now);

    private static SaveOpeningBalanceRequest NewRequest(DateOnly date, int amount) =>
        new() { Date = date, Amount = amount };

    private static OpeningBalance NewOpeningBalance(DateOnly date, int amount = OriginalAmount) =>
        new()
        {
            Date = date,
            Amount = amount,
            CreatedAt = OriginalCreatedAt,
            UpdatedAt = OriginalUpdatedAt,
        };

    private static async Task<OpeningBalanceResponse> SaveOpeningBalanceAsync(
        TestDatabase database, SaveOpeningBalanceRequest request)
    {
        using var context = database.CreateContext();
        var service = new OpeningBalanceService(context, NullLogger<OpeningBalanceService>.Instance);
        return await service.SaveAsync(request);
    }

    private static async Task<OpeningBalanceResponse> GetOpeningBalanceByDateAsync(
        TestDatabase database, DateOnly date)
    {
        using var context = database.CreateContext();
        var service = new OpeningBalanceService(context, NullLogger<OpeningBalanceService>.Instance);
        return await service.GetByDateAsync(date);
    }

    private static async Task SeedOpeningBalancesAsync(TestDatabase database, params OpeningBalance[] balances)
    {
        using var context = database.CreateContext();
        context.Set<OpeningBalance>().AddRange(balances);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<List<OpeningBalance>> FindAllOpeningBalancesAsync(TestDatabase database)
    {
        using var context = database.CreateContext();
        return await context.Set<OpeningBalance>().ToListAsync(TestContext.Current.CancellationToken);
    }
}
