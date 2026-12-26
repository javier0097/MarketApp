using MarketApp.Api.Data;
using MarketApp.Api.Entities;
using MarketApp.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace MarketApp.Api.Tests.ApiTests;

public class OpeningBalancesApiTests
{
    private const string OpeningBalancesUrl = "/api/opening-balances";

    private const string DateRequiredMessage = "Indique la fecha.";
    private const string AmountRequiredMessage = "Ingrese el saldo inicial.";
    private const string AmountRangeMessage = "El saldo inicial debe estar entre Bs 0,00 y Bs 99.999,99.";
    private const string FutureDateMessage = "La fecha no puede ser posterior a hoy.";

    // ---------- PUT /api/opening-balances ----------

    [Fact]
    public async Task Save_returns_200_with_the_date_as_year_month_day_and_the_amount()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var today = TodayText();

        using var response = await PutOpeningBalanceAsync(client, today, 200_000);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(today, body.GetProperty("date").GetString());
        Assert.Equal(200_000, body.GetProperty("amount").GetInt32());
    }

    [Theory]
    [InlineData(0)]
    [InlineData(99_999_990)]
    public async Task Save_accepts_an_amount_at_the_limits_of_the_range(int amount)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await PutOpeningBalanceAsync(client, TodayText(), amount);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(99_999_991)]
    public async Task Save_returns_400_when_the_amount_is_out_of_range(int amount)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await PutOpeningBalanceAsync(client, TodayText(), amount);
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal("amount", key);
        Assert.Equal([AmountRangeMessage], messages);
    }

    [Theory]
    [InlineData("""{"amount":200000}""", "date", DateRequiredMessage)]
    [InlineData("""{"date":null,"amount":200000}""", "date", DateRequiredMessage)]
    [InlineData("""{"date":"{date}"}""", "amount", AmountRequiredMessage)]
    [InlineData("""{"date":"{date}","amount":null}""", "amount", AmountRequiredMessage)]
    public async Task Save_returns_400_when_a_required_field_is_missing(string json, string field, string message)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await PutRawJsonAsync(client, json.Replace("{date}", TodayText()));
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal(field, key);
        Assert.Equal([message], messages);
    }

    [Fact]
    public async Task Save_returns_every_error_when_several_fields_fail()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await PutRawJsonAsync(client, "{}");
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(2, body.Errors.Count);
        Assert.Equal([DateRequiredMessage], body.Errors["date"]);
        Assert.Equal([AmountRequiredMessage], body.Errors["amount"]);
    }

    [Fact]
    public async Task Save_returns_400_when_the_date_is_after_today()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var tomorrow = DateOnly.FromDateTime(DateTime.Now).AddDays(1).ToString("yyyy-MM-dd");

        using var response = await PutOpeningBalanceAsync(client, tomorrow, 200_000);
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal("date", key);
        Assert.Equal([FutureDateMessage], messages);
    }

    [Fact]
    public async Task Save_does_not_save_an_opening_balance_when_the_date_is_after_today()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var tomorrow = DateOnly.FromDateTime(DateTime.Now).AddDays(1).ToString("yyyy-MM-dd");

        using var response = await PutOpeningBalanceAsync(client, tomorrow, 200_000);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Empty(await FindAllOpeningBalancesAsync(factory));
    }

    // ---------- GET /api/opening-balances?date= ----------

    [Fact]
    public async Task GetByDate_returns_200_with_the_date_as_year_month_day_and_the_saved_amount()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var yesterday = DateOnly.FromDateTime(DateTime.Now).AddDays(-1).ToString("yyyy-MM-dd");
        using var saved = await PutOpeningBalanceAsync(client, yesterday, 200_000);
        Assert.Equal(HttpStatusCode.OK, saved.StatusCode);

        using var response = await GetOpeningBalanceAsync(client, yesterday);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(yesterday, body.GetProperty("date").GetString());
        Assert.Equal(200_000, body.GetProperty("amount").GetInt32());
    }

    [Fact]
    public async Task GetByDate_returns_200_with_a_null_amount_when_the_day_has_no_opening_balance()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var today = TodayText();

        using var response = await GetOpeningBalanceAsync(client, today);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(today, body.GetProperty("date").GetString());
        Assert.Equal(JsonValueKind.Null, body.GetProperty("amount").ValueKind);
    }

    [Theory]
    [InlineData(OpeningBalancesUrl)]
    [InlineData(OpeningBalancesUrl + "?date=")]
    public async Task GetByDate_returns_400_when_the_date_is_missing_or_empty(string url)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await client.GetAsync(url, TestContext.Current.CancellationToken);
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal("date", key);
        Assert.Equal([DateRequiredMessage], messages);
    }

    [Fact]
    public async Task GetByDate_returns_400_when_the_date_is_after_today()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var tomorrow = DateOnly.FromDateTime(DateTime.Now).AddDays(1).ToString("yyyy-MM-dd");

        using var response = await GetOpeningBalanceAsync(client, tomorrow);
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal("date", key);
        Assert.Equal([FutureDateMessage], messages);
    }

    private static string TodayText() => DateOnly.FromDateTime(DateTime.Now).ToString("yyyy-MM-dd");

    private static Task<HttpResponseMessage> GetOpeningBalanceAsync(HttpClient client, string date) =>
        client.GetAsync($"{OpeningBalancesUrl}?date={date}", TestContext.Current.CancellationToken);

    private static Task<HttpResponseMessage> PutOpeningBalanceAsync(HttpClient client, string date, int amount) =>
        client.PutAsJsonAsync(
            OpeningBalancesUrl,
            new { date, amount },
            TestContext.Current.CancellationToken);

    private static async Task<HttpResponseMessage> PutRawJsonAsync(HttpClient client, string json)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        return await client.PutAsync(OpeningBalancesUrl, content, TestContext.Current.CancellationToken);
    }

    private static async Task<List<OpeningBalance>> FindAllOpeningBalancesAsync(ApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MarketAppDbContext>();
        return await context.Set<OpeningBalance>().ToListAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<ValidationProblemBody> ReadValidationProblemAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<ValidationProblemBody>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(body);
        return body;
    }

    private sealed record ValidationProblemBody(Dictionary<string, string[]> Errors);
}
