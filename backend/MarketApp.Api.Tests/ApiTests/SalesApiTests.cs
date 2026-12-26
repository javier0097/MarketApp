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

public class SalesApiTests
{
    private const string SalesUrl = "/api/sales";
    private const string ProductsUrl = "/api/products";
    private const string MovementsUrl = "/api/inventory-movements";

    private const string SaleDateRequiredMessage = "Ingrese la fecha de la venta.";
    private const string PaymentMethodRequiredMessage = "Indique el medio de pago.";
    private const string PaidAmountRangeMessage = "El monto pagado debe estar entre Bs 0,01 y Bs 99.999,99.";
    private const string NoteLengthMessage = "La nota no puede tener más de 500 caracteres.";
    private const string LinesRequiredMessage = "Agregue al menos un producto a la venta.";
    private const string ProductRequiredMessage = "Falta el producto.";
    private const string QuantityRequiredMessage = "Ingrese la cantidad.";
    private const string QuantityRangeMessage = "La cantidad debe estar entre 1 y 99.999.";

    private const string ProductNotFoundMessage = "El producto no existe.";
    private const string FutureDateMessage = "La fecha no puede ser posterior a hoy.";
    private const string QrWithPaidAmountMessage = "Con pago por QR no se registra el monto pagado.";
    private const string TotalAboveMaximumMessage = "El total de la venta no puede superar Bs 99.999,99.";
    private const string DateRequiredMessage = "Indique la fecha.";

    private const string Note = "Cliente frecuente";

    // ---------- POST /api/sales ----------

    [Fact]
    public async Task Create_returns_201_with_the_created_sale()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);
        var oil = await CreateProductAsync(client, "TMV00002", "Aceite Fino 1 L", 1250);

        using var response = await PostSaleAsync(
            client, NewSale([Line(milk, 2), Line(oil, 3)], paidAmount: 20000, note: Note));
        var body = await response.Content.ReadFromJsonAsync<SaleBody>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.NotNull(body);
        Assert.True(body.Id > 0);
        Assert.Equal(Yesterday(), body.SaleDate);
        Assert.Equal("Cash", body.PaymentMethod);
        Assert.Equal(20000, body.PaidAmount);
        Assert.Equal(Note, body.Note);
        Assert.Equal(16800, body.Total);
        Assert.Equal(2, body.Lines.Length);
        var milkLine = Assert.Single(body.Lines, line => line.ProductId == milk);
        Assert.Equal(2, milkLine.Quantity);
        Assert.Equal(13000, milkLine.Amount);
        var oilLine = Assert.Single(body.Lines, line => line.ProductId == oil);
        Assert.Equal(3, oilLine.Quantity);
        Assert.Equal(3800, oilLine.Amount);
    }

    [Fact]
    public async Task Create_returns_lines_whose_movement_is_an_outbound_of_the_product()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var oil = await CreateProductAsync(client, "TMV00001", "Aceite Fino 1 L", 1250);
        var sale = await CreateSaleAsync(client, NewSale([Line(oil, 3)]));
        var line = Assert.Single(sale.Lines);

        using var response = await client.GetAsync(
            $"{MovementsUrl}/{line.MovementId}", TestContext.Current.CancellationToken);
        var movement = await response.Content.ReadFromJsonAsync<MovementBody>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(movement);
        Assert.Equal(oil, movement.ProductId);
        Assert.Equal("Outbound", movement.Type);
        Assert.Equal(3, movement.Quantity);
        Assert.Equal(3800, movement.Amount);
    }

    [Fact]
    public async Task Create_sends_the_sale_date_as_year_month_day()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);

        using var response = await PostSaleAsync(client, NewSale([Line(milk)]));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal(YesterdayText(), body.GetProperty("saleDate").GetString());
    }

    [Theory]
    [InlineData("Cash")]
    [InlineData("Qr")]
    public async Task Create_accepts_and_sends_the_payment_method_by_its_name(string paymentMethod)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);

        using var response = await PostSaleAsync(client, NewSale([Line(milk)], paymentMethod));
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(paymentMethod, body.GetProperty("paymentMethod").GetString());
    }

    [Theory]
    [InlineData("""{"saleDate":"{date}","paymentMethod":"Cash","lines":[{"productId":{productId},"quantity":1}]}""")]
    [InlineData("""{"saleDate":"{date}","paymentMethod":"Cash","paidAmount":null,"note":null,"lines":[{"productId":{productId},"quantity":1}]}""")]
    [InlineData("""{"saleDate":"{date}","paymentMethod":"Cash","note":"","lines":[{"productId":{productId},"quantity":1}]}""")]
    public async Task Create_accepts_a_request_without_a_paid_amount_or_a_note(string json)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);

        using var response = await PostRawJsonAsync(client, FillTemplate(json, milk));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData(1)]
    [InlineData(99999)]
    public async Task Create_accepts_a_quantity_at_the_limits_of_the_range(int quantity)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var product = await CreateProductAsync(client, "TMV00001", "Caramelo", 1000);

        using var response = await PostSaleAsync(client, NewSale([Line(product, quantity)]));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Create_accepts_the_highest_paid_amount()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);

        using var response = await PostSaleAsync(client, NewSale([Line(milk)], paidAmount: 99_999_990));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Fact]
    public async Task Create_accepts_a_note_of_500_characters()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);

        using var response = await PostSaleAsync(client, NewSale([Line(milk)], note: new string('A', 500)));

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
    }

    [Theory]
    [InlineData("""{"paymentMethod":"Cash","lines":[{"productId":{productId},"quantity":1}]}""", "saleDate", SaleDateRequiredMessage)]
    [InlineData("""{"saleDate":null,"paymentMethod":"Cash","lines":[{"productId":{productId},"quantity":1}]}""", "saleDate", SaleDateRequiredMessage)]
    [InlineData("""{"saleDate":"{date}","lines":[{"productId":{productId},"quantity":1}]}""", "paymentMethod", PaymentMethodRequiredMessage)]
    [InlineData("""{"saleDate":"{date}","paymentMethod":null,"lines":[{"productId":{productId},"quantity":1}]}""", "paymentMethod", PaymentMethodRequiredMessage)]
    [InlineData("""{"saleDate":"{date}","paymentMethod":"Cash"}""", "lines", LinesRequiredMessage)]
    [InlineData("""{"saleDate":"{date}","paymentMethod":"Cash","lines":null}""", "lines", LinesRequiredMessage)]
    [InlineData("""{"saleDate":"{date}","paymentMethod":"Cash","lines":[]}""", "lines", LinesRequiredMessage)]
    [InlineData("""{"saleDate":"{date}","paymentMethod":"Cash","lines":[{"quantity":1}]}""", "lines[0].productId", ProductRequiredMessage)]
    [InlineData("""{"saleDate":"{date}","paymentMethod":"Cash","lines":[{"productId":null,"quantity":1}]}""", "lines[0].productId", ProductRequiredMessage)]
    [InlineData("""{"saleDate":"{date}","paymentMethod":"Cash","lines":[{"productId":{productId}}]}""", "lines[0].quantity", QuantityRequiredMessage)]
    [InlineData("""{"saleDate":"{date}","paymentMethod":"Cash","lines":[{"productId":{productId},"quantity":null}]}""", "lines[0].quantity", QuantityRequiredMessage)]
    public async Task Create_returns_400_when_a_required_field_is_missing(string json, string field, string message)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);

        using var response = await PostRawJsonAsync(client, FillTemplate(json, milk));
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal(field, key);
        Assert.Equal([message], messages);
    }

    [Fact]
    public async Task Create_returns_400_when_the_payment_method_is_unknown()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);

        using var response = await PostSaleAsync(client, NewSale([Line(milk)], paymentMethod: "Card"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Theory]
    [InlineData(9)]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(99_999_991)]
    public async Task Create_returns_400_when_the_paid_amount_is_out_of_range(int paidAmount)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);

        using var response = await PostSaleAsync(client, NewSale([Line(milk)], paidAmount: paidAmount));
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal("paidAmount", key);
        Assert.Equal([PaidAmountRangeMessage], messages);
    }

    [Fact]
    public async Task Create_returns_400_when_the_outer_spaces_take_the_note_over_500_characters()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);
        var note = new string('A', 499) + "  ";

        using var response = await PostSaleAsync(client, NewSale([Line(milk)], note: note));
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal("note", key);
        Assert.Equal([NoteLengthMessage], messages);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100000)]
    public async Task Create_returns_400_when_the_quantity_is_out_of_range(int quantity)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);

        using var response = await PostSaleAsync(client, NewSale([Line(milk, quantity)]));
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal("lines[0].quantity", key);
        Assert.Equal([QuantityRangeMessage], messages);
    }

    [Fact]
    public async Task Create_points_a_line_error_to_the_position_of_the_line()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);
        var oil = await CreateProductAsync(client, "TMV00002", "Aceite Fino 1 L", 1250);

        using var response = await PostSaleAsync(client, NewSale([Line(milk), Line(oil, 0)]));
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal("lines[1].quantity", key);
        Assert.Equal([QuantityRangeMessage], messages);
    }

    [Fact]
    public async Task Create_returns_every_error_when_several_fields_fail()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();

        using var response = await PostRawJsonAsync(client, "{}");
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(3, body.Errors.Count);
        Assert.Equal([SaleDateRequiredMessage], body.Errors["saleDate"]);
        Assert.Equal([PaymentMethodRequiredMessage], body.Errors["paymentMethod"]);
        Assert.Equal([LinesRequiredMessage], body.Errors["lines"]);
    }

    // Line 0 has no product, line 1 is valid, line 2 has a quantity of 0.
    [Fact]
    public async Task Create_returns_the_errors_of_every_failing_line()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);
        var oil = await CreateProductAsync(client, "TMV00002", "Aceite Fino 1 L", 1250);
        var json = FillTemplate(
            """{"saleDate":"{date}","paymentMethod":"Cash","lines":[{"productId":null,"quantity":1},{"productId":{productId},"quantity":1},{"productId":{otherId},"quantity":0}]}""",
            milk).Replace("{otherId}", oil.ToString());

        using var response = await PostRawJsonAsync(client, json);
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Equal(2, body.Errors.Count);
        Assert.Equal([ProductRequiredMessage], body.Errors["lines[0].productId"]);
        Assert.Equal([QuantityRangeMessage], body.Errors["lines[2].quantity"]);
    }

    [Fact]
    public async Task Create_returns_400_when_the_product_of_a_line_does_not_exist()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);

        using var response = await PostSaleAsync(client, NewSale([Line(milk), Line(milk + 1)]));
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal("lines[1].productId", key);
        Assert.Equal([ProductNotFoundMessage], messages);
    }

    [Fact]
    public async Task Create_returns_400_when_the_sale_date_is_after_today()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);
        var tomorrow = DateOnly.FromDateTime(DateTime.Now).AddDays(1).ToString("yyyy-MM-dd");

        using var response = await PostSaleAsync(client, NewSale([Line(milk)], saleDate: tomorrow));
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal("saleDate", key);
        Assert.Equal([FutureDateMessage], messages);
    }

    [Fact]
    public async Task Create_returns_400_when_a_qr_payment_has_a_paid_amount()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);

        using var response = await PostSaleAsync(client, NewSale([Line(milk)], "Qr", paidAmount: 10000));
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal("paidAmount", key);
        Assert.Equal([QrWithPaidAmountMessage], messages);
    }

    [Fact]
    public async Task Create_returns_400_when_the_total_is_above_the_maximum()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var product = await CreateProductAsync(client, "TMV00001", "Pedido mayorista", 9_999_990);

        using var response = await PostSaleAsync(client, NewSale([Line(product, 11)]));
        var body = await ReadValidationProblemAsync(response);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (key, messages) = Assert.Single(body.Errors);
        Assert.Equal("total", key);
        Assert.Equal([TotalAboveMaximumMessage], messages);
    }

    [Theory]
    [InlineData("request validation")]
    [InlineData("service validation")]
    public async Task Create_saves_neither_the_sale_nor_any_movement_when_the_request_is_rejected(
        string failingValidation)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);
        var secondLine = failingValidation == "request validation" ? Line(milk, 0) : Line(milk + 1);

        using var response = await PostSaleAsync(client, NewSale([Line(milk), secondLine]));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var (sales, movements) = await CountSavedAsync(factory);
        Assert.Equal(0, sales);
        Assert.Equal(0, movements);
    }

    // ---------- GET /api/sales?date= ----------

    [Fact]
    public async Task List_returns_200_with_the_fields_of_a_sale_of_the_requested_date()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);
        var oil = await CreateProductAsync(client, "TMV00002", "Aceite Fino 1 L", 1250);
        var before = DateTime.UtcNow;
        var created = await CreateSaleAsync(
            client, NewSale([Line(milk, 2), Line(oil, 3)], paidAmount: 20000, note: Note));
        var after = DateTime.UtcNow;

        using var response = await GetSalesAsync(client, YesterdayText());
        var body = await response.Content.ReadFromJsonAsync<List<ListedSaleBody>>(
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        var sale = Assert.Single(body);
        Assert.Equal(created.Id, sale.Id);
        Assert.Equal(Yesterday(), sale.SaleDate);
        Assert.InRange(sale.CreatedAt, before, after);
        Assert.Equal("Cash", sale.PaymentMethod);
        Assert.Equal(20000, sale.PaidAmount);
        Assert.Equal(Note, sale.Note);
        Assert.Equal(16800, sale.Total);
        Assert.Equal(2, sale.Lines.Length);
        var milkLine = Assert.Single(sale.Lines, line => line.ProductId == milk);
        Assert.Equal(created.Lines.Single(line => line.ProductId == milk).MovementId, milkLine.MovementId);
        Assert.Equal("TMV00001", milkLine.ProductCode);
        Assert.Equal("Leche entera 1 L", milkLine.ProductName);
        Assert.Equal(2, milkLine.Quantity);
        Assert.Equal(13000, milkLine.Amount);
        var oilLine = Assert.Single(sale.Lines, line => line.ProductId == oil);
        Assert.Equal(created.Lines.Single(line => line.ProductId == oil).MovementId, oilLine.MovementId);
        Assert.Equal("TMV00002", oilLine.ProductCode);
        Assert.Equal("Aceite Fino 1 L", oilLine.ProductName);
        Assert.Equal(3, oilLine.Quantity);
        Assert.Equal(3800, oilLine.Amount);
    }

    [Fact]
    public async Task List_returns_200_with_an_empty_list_when_no_sale_has_the_requested_date()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);
        await CreateSaleAsync(client, NewSale([Line(milk)]));
        var dayBefore = Yesterday().AddDays(-1).ToString("yyyy-MM-dd");

        using var response = await GetSalesAsync(client, dayBefore);
        var body = await response.Content.ReadFromJsonAsync<List<ListedSaleBody>>(
            TestContext.Current.CancellationToken);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.NotNull(body);
        Assert.Empty(body);
    }

    [Fact]
    public async Task List_sends_the_sale_date_as_year_month_day()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);
        await CreateSaleAsync(client, NewSale([Line(milk)]));

        var sale = await GetSingleSaleJsonAsync(client, YesterdayText());

        Assert.Equal(YesterdayText(), sale.GetProperty("saleDate").GetString());
    }

    [Fact]
    public async Task List_sends_the_creation_date_in_utc()
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);
        await CreateSaleAsync(client, NewSale([Line(milk)]));

        var sale = await GetSingleSaleJsonAsync(client, YesterdayText());

        var createdAt = sale.GetProperty("createdAt").GetString();
        Assert.NotNull(createdAt);
        Assert.EndsWith("Z", createdAt);
    }

    [Theory]
    [InlineData("Cash")]
    [InlineData("Qr")]
    public async Task List_sends_the_payment_method_by_its_name(string paymentMethod)
    {
        using var factory = new ApiFactory();
        using var client = factory.CreateClient();
        var milk = await CreateProductAsync(client, "TMV00001", "Leche entera 1 L", 6500);
        await CreateSaleAsync(client, NewSale([Line(milk)], paymentMethod));

        var sale = await GetSingleSaleJsonAsync(client, YesterdayText());

        Assert.Equal(paymentMethod, sale.GetProperty("paymentMethod").GetString());
    }

    [Theory]
    [InlineData(SalesUrl)]
    [InlineData(SalesUrl + "?date=")]
    public async Task List_returns_400_when_the_date_is_missing_or_empty(string url)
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

    private static Task<HttpResponseMessage> GetSalesAsync(HttpClient client, string date) =>
        client.GetAsync($"{SalesUrl}?date={date}", TestContext.Current.CancellationToken);

    private static async Task<JsonElement> GetSingleSaleJsonAsync(HttpClient client, string date)
    {
        using var response = await GetSalesAsync(client, date);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>(TestContext.Current.CancellationToken);
        Assert.Equal(1, body.GetArrayLength());
        return body[0];
    }

    private static DateOnly Yesterday() => DateOnly.FromDateTime(DateTime.Now).AddDays(-1);

    private static string YesterdayText() => Yesterday().ToString("yyyy-MM-dd");

    private static object NewSale(
        object[] lines,
        string paymentMethod = "Cash",
        int? paidAmount = null,
        string? note = null,
        string? saleDate = null) =>
        new { saleDate = saleDate ?? YesterdayText(), paymentMethod, paidAmount, note, lines };

    private static object Line(int productId, int quantity = 1) => new { productId, quantity };

    private static string FillTemplate(string json, int productId) =>
        json.Replace("{date}", YesterdayText()).Replace("{productId}", productId.ToString());

    private static Task<HttpResponseMessage> PostSaleAsync(HttpClient client, object sale) =>
        client.PostAsJsonAsync(SalesUrl, sale, TestContext.Current.CancellationToken);

    private static async Task<HttpResponseMessage> PostRawJsonAsync(HttpClient client, string json)
    {
        using var content = new StringContent(json, Encoding.UTF8, "application/json");
        return await client.PostAsync(SalesUrl, content, TestContext.Current.CancellationToken);
    }

    private static async Task<SaleBody> CreateSaleAsync(HttpClient client, object sale)
    {
        using var response = await PostSaleAsync(client, sale);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<SaleBody>(TestContext.Current.CancellationToken);
        Assert.NotNull(body);
        return body;
    }

    private static async Task<int> CreateProductAsync(HttpClient client, string code, string name, int salePrice)
    {
        using var response = await client.PostAsJsonAsync(
            ProductsUrl,
            new { code, name, salePrice },
            TestContext.Current.CancellationToken);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<ProductBody>(TestContext.Current.CancellationToken);
        Assert.NotNull(body);
        return body.Id;
    }

    private static async Task<(int Sales, int Movements)> CountSavedAsync(ApiFactory factory)
    {
        using var scope = factory.Services.CreateScope();
        var context = scope.ServiceProvider.GetRequiredService<MarketAppDbContext>();
        var sales = await context.Set<Sale>().CountAsync(TestContext.Current.CancellationToken);
        var movements = await context.Set<InventoryMovement>().CountAsync(TestContext.Current.CancellationToken);
        return (sales, movements);
    }

    private static async Task<ValidationProblemBody> ReadValidationProblemAsync(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<ValidationProblemBody>(
            TestContext.Current.CancellationToken);
        Assert.NotNull(body);
        return body;
    }

    private sealed record ProductBody(int Id);

    private sealed record SaleBody(
        int Id,
        DateOnly SaleDate,
        string PaymentMethod,
        int? PaidAmount,
        string? Note,
        int Total,
        SaleLineBody[] Lines);

    private sealed record SaleLineBody(int MovementId, int ProductId, int Quantity, int Amount);

    private sealed record ListedSaleBody(
        int Id,
        DateOnly SaleDate,
        DateTime CreatedAt,
        string? PaymentMethod,
        int? PaidAmount,
        string? Note,
        int Total,
        ListedSaleLineBody[] Lines);

    private sealed record ListedSaleLineBody(
        int MovementId, int ProductId, string ProductCode, string ProductName, int Quantity, int Amount);

    private sealed record MovementBody(int ProductId, string Type, int Quantity, int Amount);

    private sealed record ValidationProblemBody(Dictionary<string, string[]> Errors);
}
