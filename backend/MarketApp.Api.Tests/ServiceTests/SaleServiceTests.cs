using MarketApp.Api.Dtos.Requests;
using MarketApp.Api.Dtos.Responses;
using MarketApp.Api.Entities;
using MarketApp.Api.Enums;
using MarketApp.Api.Exceptions;
using MarketApp.Api.Services;
using MarketApp.Api.Tests.Support;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace MarketApp.Api.Tests.ServiceTests;

// CreateAsync relies on MovementDateHelper, SaleHelper.LineAmount and MoneyHelper.Format, which have
// their own tests. Here each one gets only the minimum cases that show the service uses it correctly.
public class SaleServiceTests
{
    private const string FutureDateMessage = "La fecha no puede ser posterior a hoy.";
    private const string ProductNotFoundMessage = "El producto no existe.";
    private const string TotalAboveMaximumMessage = "El total de la venta no puede superar Bs 99.999,99.";
    private const string QrWithPaidAmountMessage = "Con pago por QR no se registra el monto pagado.";
    private const int RoundedPrice = 1250;
    private const int RoundedQuantity = 3;
    private const int RoundedAmount = 3800;

    private const string Note = "Cliente frecuente";

    private static readonly DateOnly SaleDay = new(2026, 12, 10);

    // ---------- CreateAsync ----------

    [Fact]
    public async Task Saves_the_payment_method_the_paid_amount_and_the_note_of_the_sale()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var request = NewRequest(Line(milk.Id, RoundedQuantity)) with { PaidAmount = 5000, Note = Note };

        var response = await CreateSaleAsync(database, request);

        var sale = await FindSaleAsync(database, response.Id);
        Assert.Equal(PaymentMethod.Cash, sale.PaymentMethod);
        Assert.Equal(5000, sale.PaidAmount);
        Assert.Equal(Note, sale.Note);
    }

    [Fact]
    public async Task Saves_one_movement_per_line_with_its_product_quantity_and_amount()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", 6500);
        var oil = await SeedProductAsync(database, "Aceite Fino 1 L", 20000);

        var response = await CreateSaleAsync(database, NewRequest(Line(milk.Id, 2), Line(oil.Id, 3)));

        var movements = await FindMovementsOfSaleAsync(database, response.Id);
        Assert.Equal(2, movements.Count);
        var milkMovement = Assert.Single(movements, movement => movement.ProductId == milk.Id);
        Assert.Equal(2, milkMovement.Quantity);
        Assert.Equal(13000, milkMovement.Amount);
        var oilMovement = Assert.Single(movements, movement => movement.ProductId == oil.Id);
        Assert.Equal(3, oilMovement.Quantity);
        Assert.Equal(60000, oilMovement.Amount);
    }

    [Fact]
    public async Task Saves_the_line_amount_rounded_to_ten_cents()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);

        var response = await CreateSaleAsync(database, NewRequest(Line(milk.Id, RoundedQuantity)));

        var movement = Assert.Single(await FindMovementsOfSaleAsync(database, response.Id));
        Assert.Equal(RoundedAmount, movement.Amount);
    }

    [Fact]
    public async Task Links_the_movements_of_its_lines_and_no_other_to_the_sale()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var inbound = await SeedInboundAsync(database, milk.Id, 24);

        var response = await CreateSaleAsync(database, NewRequest(Line(milk.Id, 2)));

        var linked = Assert.Single(await FindMovementsOfSaleAsync(database, response.Id));
        Assert.NotEqual(inbound.Id, linked.Id);
        var unlinked = await FindMovementAsync(database, inbound.Id);
        Assert.Null(unlinked.SaleId);
    }

    [Fact]
    public async Task Saves_the_sale_date_as_the_date_of_every_movement()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", 6500);
        var oil = await SeedProductAsync(database, "Aceite Fino 1 L", 20000);
        var saleDate = Today().AddDays(-3);
        var request = NewRequest(Line(milk.Id), Line(oil.Id)) with { SaleDate = saleDate };

        var response = await CreateSaleAsync(database, request);

        var movements = await FindMovementsOfSaleAsync(database, response.Id);
        Assert.Equal(2, movements.Count);
        Assert.All(movements, movement => Assert.Equal(saleDate, movement.MovementDate));
    }

    [Fact]
    public async Task Saves_the_movements_as_outbound_not_voided_and_without_a_void_reason()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", 6500);
        var oil = await SeedProductAsync(database, "Aceite Fino 1 L", 20000);

        var response = await CreateSaleAsync(database, NewRequest(Line(milk.Id), Line(oil.Id)));

        var movements = await FindMovementsOfSaleAsync(database, response.Id);
        Assert.Equal(2, movements.Count);
        Assert.All(movements, movement =>
        {
            Assert.Equal(MovementType.Outbound, movement.Type);
            Assert.False(movement.IsVoided);
            Assert.Null(movement.VoidReason);
        });
    }

    [Fact]
    public async Task Saves_the_note_only_in_the_sale_and_not_in_its_movements()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", 6500);
        var oil = await SeedProductAsync(database, "Aceite Fino 1 L", 20000);
        var request = NewRequest(Line(milk.Id), Line(oil.Id)) with { Note = Note };

        var response = await CreateSaleAsync(database, request);

        var movements = await FindMovementsOfSaleAsync(database, response.Id);
        Assert.Equal(2, movements.Count);
        Assert.All(movements, movement => Assert.Null(movement.Note));
    }

    [Fact]
    public async Task Sets_the_creation_date_of_the_movements_to_the_current_utc_time()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);

        var before = DateTime.UtcNow;
        var response = await CreateSaleAsync(database, NewRequest(Line(milk.Id)));
        var after = DateTime.UtcNow;

        var movement = Assert.Single(await FindMovementsOfSaleAsync(database, response.Id));
        Assert.InRange(movement.CreatedAt, before, after);
    }

    [Fact]
    public async Task Sets_the_update_date_of_the_movements_equal_to_their_creation_date()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);

        var response = await CreateSaleAsync(database, NewRequest(Line(milk.Id)));

        var movement = Assert.Single(await FindMovementsOfSaleAsync(database, response.Id));
        Assert.Equal(movement.CreatedAt, movement.UpdatedAt);
    }

    [Fact]
    public async Task Saves_the_note_without_outer_spaces()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var request = NewRequest(Line(milk.Id)) with { Note = "  Cliente frecuente  " };

        var response = await CreateSaleAsync(database, request);

        var sale = await FindSaleAsync(database, response.Id);
        Assert.Equal(Note, sale.Note);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Saves_no_note_when_the_note_is_missing_or_blank(string? note)
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var request = NewRequest(Line(milk.Id)) with { Note = note };

        var response = await CreateSaleAsync(database, request);

        var sale = await FindSaleAsync(database, response.Id);
        Assert.Null(sale.Note);
    }

    [Fact]
    public async Task Accepts_selling_more_units_than_the_stock()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        await SeedInboundAsync(database, milk.Id, 2);

        var response = await CreateSaleAsync(database, NewRequest(Line(milk.Id, 5)));

        var movement = Assert.Single(await FindMovementsOfSaleAsync(database, response.Id));
        Assert.Equal(5, movement.Quantity);
    }

    [Fact]
    public async Task Returns_the_saved_sale_with_its_date_payment_and_note()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var saleDate = Today().AddDays(-2);
        var request = NewRequest(Line(milk.Id, RoundedQuantity)) with
        {
            SaleDate = saleDate,
            PaidAmount = 5000,
            Note = Note,
        };

        var response = await CreateSaleAsync(database, request);

        var sale = Assert.Single(await FindAllSalesAsync(database));
        Assert.Equal(sale.Id, response.Id);
        Assert.Equal(saleDate, response.SaleDate);
        Assert.Equal(PaymentMethod.Cash, response.PaymentMethod);
        Assert.Equal(5000, response.PaidAmount);
        Assert.Equal(Note, response.Note);
    }

    [Fact]
    public async Task Returns_the_note_without_outer_spaces()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var request = NewRequest(Line(milk.Id)) with { Note = "  Cliente frecuente  " };

        var response = await CreateSaleAsync(database, request);

        Assert.Equal(Note, response.Note);
    }

    [Fact]
    public async Task Returns_each_line_with_its_saved_movement_product_quantity_and_amount()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", 6500);
        var oil = await SeedProductAsync(database, "Aceite Fino 1 L", RoundedPrice);

        var response = await CreateSaleAsync(
            database, NewRequest(Line(milk.Id, 2), Line(oil.Id, RoundedQuantity)));

        var movements = await FindMovementsOfSaleAsync(database, response.Id);
        Assert.Equal(2, response.Lines.Count);
        var milkLine = Assert.Single(response.Lines, line => line.ProductId == milk.Id);
        Assert.Equal(movements.Single(movement => movement.ProductId == milk.Id).Id, milkLine.MovementId);
        Assert.Equal(2, milkLine.Quantity);
        Assert.Equal(13000, milkLine.Amount);
        var oilLine = Assert.Single(response.Lines, line => line.ProductId == oil.Id);
        Assert.Equal(movements.Single(movement => movement.ProductId == oil.Id).Id, oilLine.MovementId);
        Assert.Equal(RoundedQuantity, oilLine.Quantity);
        Assert.Equal(RoundedAmount, oilLine.Amount);
    }

    [Fact]
    public async Task Returns_the_total_as_the_sum_of_the_rounded_line_amounts()
    {
        using var database = new TestDatabase();
        var bread = await SeedProductAsync(database, "Pan de batalla", 1249);
        var egg = await SeedProductAsync(database, "Huevo", 1249);

        var response = await CreateSaleAsync(database, NewRequest(Line(bread.Id), Line(egg.Id)));

        Assert.Equal(2400, response.Total);
    }

    [Fact]
    public async Task Rejects_a_sale_date_after_today()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var request = NewRequest(Line(milk.Id)) with { SaleDate = Today().AddDays(1) };

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => CreateSaleAsync(database, request));

        Assert.Equal("SaleDate", exception.Field);
        Assert.Equal(FutureDateMessage, exception.Message);
    }

    [Fact]
    public async Task Rejects_a_sale_date_more_than_one_year_before_today()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var oneYearAgo = Today().AddYears(-1);
        var request = NewRequest(Line(milk.Id)) with { SaleDate = oneYearAgo.AddDays(-1) };

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => CreateSaleAsync(database, request));

        Assert.Equal("SaleDate", exception.Field);
        Assert.Equal($"La fecha no puede ser anterior al {oneYearAgo:dd'/'MM'/'yyyy}.", exception.Message);
    }

    [Fact]
    public async Task Rejects_a_product_that_does_not_exist_pointing_to_its_line()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var request = NewRequest(Line(milk.Id), Line(milk.Id + 1));

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => CreateSaleAsync(database, request));

        Assert.Equal("lines[1].productId", exception.Field);
        Assert.Equal(ProductNotFoundMessage, exception.Message);
    }

    [Fact]
    public async Task Rejects_a_deactivated_product_pointing_to_its_line()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var oil = await SeedProductAsync(database, "Aceite Fino 1 L", 20000, isActive: false);
        var request = NewRequest(Line(milk.Id), Line(oil.Id));

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => CreateSaleAsync(database, request));

        Assert.Equal("lines[1].productId", exception.Field);
        Assert.Equal("Aceite Fino 1 L está desactivado y no se puede vender.", exception.Message);
    }

    [Fact]
    public async Task Rejects_a_repeated_product_pointing_to_the_line_that_repeats_it()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var bread = await SeedProductAsync(database, "Pan de batalla", 500);
        var request = NewRequest(Line(milk.Id, 2), Line(bread.Id), Line(milk.Id, 5));

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => CreateSaleAsync(database, request));

        Assert.Equal("lines[2].productId", exception.Field);
        Assert.Equal(
            "Leche entera 1 L ya está en la venta. Cambie la cantidad en su primera línea.",
            exception.Message);
    }

    [Fact]
    public async Task Accepts_the_highest_total_below_the_maximum()
    {
        using var database = new TestDatabase();
        var first = await SeedProductAsync(database, "Pedido mayorista A", 50_000_000);
        var second = await SeedProductAsync(database, "Pedido mayorista B", 49_999_900);

        var response = await CreateSaleAsync(database, NewRequest(Line(first.Id), Line(second.Id)));

        Assert.Equal(99_999_900, response.Total);
        Assert.Equal(2, (await FindMovementsOfSaleAsync(database, response.Id)).Count);
    }

    [Fact]
    public async Task Rejects_a_total_above_the_maximum_even_when_every_line_is_below_it()
    {
        using var database = new TestDatabase();
        var first = await SeedProductAsync(database, "Pedido mayorista A", 50_000_000);
        var second = await SeedProductAsync(database, "Pedido mayorista B", 50_000_000);
        var request = NewRequest(Line(first.Id), Line(second.Id));

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => CreateSaleAsync(database, request));

        Assert.Equal("total", exception.Field);
        Assert.Equal(TotalAboveMaximumMessage, exception.Message);
    }

    [Fact]
    public async Task Rejects_a_total_that_exceeds_the_maximum_once_rounded()
    {
        using var database = new TestDatabase();
        var product = await SeedProductAsync(database, "Pedido mayorista", 99_999_950);
        var request = NewRequest(Line(product.Id));

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => CreateSaleAsync(database, request));

        Assert.Equal("total", exception.Field);
        Assert.Equal(TotalAboveMaximumMessage, exception.Message);
    }

    [Fact]
    public async Task Rejects_a_line_amount_beyond_the_int_range_as_a_total_above_the_maximum()
    {
        using var database = new TestDatabase();
        var product = await SeedProductAsync(database, "Pedido mayorista", int.MaxValue);
        var request = NewRequest(Line(product.Id, 2));

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => CreateSaleAsync(database, request));

        Assert.Equal("total", exception.Field);
        Assert.Equal(TotalAboveMaximumMessage, exception.Message);
    }

    [Fact]
    public async Task Rejects_a_total_beyond_the_int_range_as_above_the_maximum()
    {
        using var database = new TestDatabase();
        var first = await SeedProductAsync(database, "Pedido mayorista A", int.MaxValue);
        var second = await SeedProductAsync(database, "Pedido mayorista B", int.MaxValue);
        var request = NewRequest(Line(first.Id), Line(second.Id));

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => CreateSaleAsync(database, request));

        Assert.Equal("total", exception.Field);
        Assert.Equal(TotalAboveMaximumMessage, exception.Message);
    }

    [Fact]
    public async Task Accepts_a_cash_payment_without_a_paid_amount()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var request = NewRequest(Line(milk.Id)) with { PaymentMethod = PaymentMethod.Cash, PaidAmount = null };

        var response = await CreateSaleAsync(database, request);

        var sale = await FindSaleAsync(database, response.Id);
        Assert.Equal(PaymentMethod.Cash, sale.PaymentMethod);
        Assert.Null(sale.PaidAmount);
    }

    [Fact]
    public async Task Accepts_a_cash_payment_equal_to_the_total()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var request = NewRequest(Line(milk.Id, RoundedQuantity)) with { PaidAmount = RoundedAmount };

        var response = await CreateSaleAsync(database, request);

        var sale = await FindSaleAsync(database, response.Id);
        Assert.Equal(RoundedAmount, sale.PaidAmount);
    }

    [Fact]
    public async Task Rejects_a_paid_amount_lower_than_the_total_with_the_missing_amount()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var request = NewRequest(Line(milk.Id, RoundedQuantity)) with { PaidAmount = 3000 };

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => CreateSaleAsync(database, request));

        Assert.Equal("PaidAmount", exception.Field);
        Assert.Equal("El monto pagado no cubre el total. Faltan Bs 0,80.", exception.Message);
    }

    // Paying Bs 3,75 covers the exact amount (Bs 1,25 x 3) but not the rounded total, Bs 3,80.
    [Fact]
    public async Task Compares_the_paid_amount_with_the_rounded_total()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var request = NewRequest(Line(milk.Id, RoundedQuantity)) with { PaidAmount = 3750 };

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => CreateSaleAsync(database, request));

        Assert.Equal("PaidAmount", exception.Field);
        Assert.Equal("El monto pagado no cubre el total. Faltan Bs 0,05.", exception.Message);
    }

    [Fact]
    public async Task Accepts_a_qr_payment_without_a_paid_amount()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var request = NewRequest(Line(milk.Id)) with { PaymentMethod = PaymentMethod.Qr, PaidAmount = null };

        var response = await CreateSaleAsync(database, request);

        var sale = await FindSaleAsync(database, response.Id);
        Assert.Equal(PaymentMethod.Qr, sale.PaymentMethod);
        Assert.Null(sale.PaidAmount);
    }

    [Theory]
    [InlineData(RoundedAmount)]
    [InlineData(5000)]
    public async Task Rejects_a_paid_amount_with_a_qr_payment(int paidAmount)
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var request = NewRequest(Line(milk.Id, RoundedQuantity)) with
        {
            PaymentMethod = PaymentMethod.Qr,
            PaidAmount = paidAmount,
        };

        var exception = await Assert.ThrowsAsync<FieldValidationException>(
            () => CreateSaleAsync(database, request));

        Assert.Equal("PaidAmount", exception.Field);
        Assert.Equal(QrWithPaidAmountMessage, exception.Message);
    }

    // ---------- CreateAsync: rejected sales ----------

    // Every request starts with a valid line, so the rejection must also discard it.
    [Theory]
    [InlineData("sale date after today")]
    [InlineData("sale date more than one year before today")]
    [InlineData("product that does not exist")]
    [InlineData("deactivated product")]
    [InlineData("repeated product")]
    [InlineData("total above the maximum")]
    [InlineData("QR payment with a paid amount")]
    [InlineData("paid amount lower than the total")]
    public async Task Saves_neither_the_sale_nor_any_movement_when_the_sale_is_rejected(string reason)
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var oil = await SeedProductAsync(database, "Aceite Fino 1 L", 20000, isActive: false);
        var wholesale = await SeedProductAsync(database, "Pedido mayorista", 100_000_000);
        var request = RejectedRequest(reason, milk.Id, oil.Id, wholesale.Id);

        await Assert.ThrowsAsync<FieldValidationException>(() => CreateSaleAsync(database, request));

        using var verification = database.CreateContext();
        var sales = await verification.Set<Sale>().CountAsync(TestContext.Current.CancellationToken);
        var movements = await verification.Set<InventoryMovement>().CountAsync(TestContext.Current.CancellationToken);
        Assert.Equal(0, sales);
        Assert.Equal(0, movements);
    }

    // ---------- GetByDateAsync ----------

    [Fact]
    public async Task Returns_an_empty_list_when_no_sale_has_the_requested_date()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        await SeedSaleAsync(database, milk.Id, SaleDay.AddDays(-1), At(SaleDay.AddDays(-1), 12));

        var sales = await GetSalesByDateAsync(database, SaleDay);

        Assert.Empty(sales);
    }

    [Fact]
    public async Task Returns_only_the_sales_whose_sale_date_is_the_requested_date()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        await SeedSaleAsync(database, milk.Id, SaleDay.AddDays(-1), At(SaleDay.AddDays(-1), 12));
        var first = await SeedSaleAsync(database, milk.Id, SaleDay, At(SaleDay, 10));
        var second = await SeedSaleAsync(database, milk.Id, SaleDay, At(SaleDay, 15));
        await SeedSaleAsync(database, milk.Id, SaleDay.AddDays(1), At(SaleDay.AddDays(1), 12));

        var sales = await GetSalesByDateAsync(database, SaleDay);

        Assert.Equal(new[] { first.Id, second.Id }, sales.Select(sale => sale.Id).OrderBy(id => id));
    }

    [Fact]
    public async Task Returns_a_sale_on_its_sale_date_when_it_was_registered_on_a_later_day()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var sale = await SeedSaleAsync(database, milk.Id, SaleDay.AddDays(-1), At(SaleDay, 15));

        var sales = await GetSalesByDateAsync(database, SaleDay.AddDays(-1));

        Assert.Equal(sale.Id, Assert.Single(sales).Id);
    }

    [Fact]
    public async Task Leaves_out_of_the_registration_day_a_sale_whose_sale_date_is_earlier()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        await SeedSaleAsync(database, milk.Id, SaleDay.AddDays(-1), At(SaleDay, 15));

        var sales = await GetSalesByDateAsync(database, SaleDay);

        Assert.Empty(sales);
    }

    [Fact]
    public async Task Orders_the_sales_from_the_latest_registered_to_the_earliest()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var morning = await SeedSaleAsync(database, milk.Id, SaleDay, At(SaleDay, 9));
        var evening = await SeedSaleAsync(database, milk.Id, SaleDay, At(SaleDay, 19));
        var afternoon = await SeedSaleAsync(database, milk.Id, SaleDay, At(SaleDay, 14));

        var sales = await GetSalesByDateAsync(database, SaleDay);

        Assert.Equal(new[] { evening.Id, afternoon.Id, morning.Id }, sales.Select(sale => sale.Id));
    }

    [Fact]
    public async Task Orders_sales_registered_at_the_same_time_from_the_highest_id()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var first = await SeedSaleAsync(database, milk.Id, SaleDay, At(SaleDay, 12));
        var second = await SeedSaleAsync(database, milk.Id, SaleDay, At(SaleDay, 12));

        var sales = await GetSalesByDateAsync(database, SaleDay);

        Assert.Equal(new[] { second.Id, first.Id }, sales.Select(sale => sale.Id));
    }

    [Fact]
    public async Task Returns_the_id_sale_date_creation_time_payment_and_note_of_the_sale()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        var createdAt = At(SaleDay, 14, 35);
        var seeded = await SeedSaleAsync(
            database,
            new Sale { PaymentMethod = PaymentMethod.Cash, PaidAmount = 5000, Note = Note },
            SaleDay,
            createdAt,
            (milk.Id, RoundedQuantity, RoundedAmount));

        var sale = Assert.Single(await GetSalesByDateAsync(database, SaleDay));

        Assert.Equal(seeded.Id, sale.Id);
        Assert.Equal(SaleDay, sale.SaleDate);
        Assert.Equal(createdAt, sale.CreatedAt);
        Assert.Equal(PaymentMethod.Cash, sale.PaymentMethod);
        Assert.Equal(5000, sale.PaidAmount);
        Assert.Equal(Note, sale.Note);
    }

    [Fact]
    public async Task Returns_a_sale_recorded_without_payment_data_with_no_payment_method_and_no_paid_amount()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        await SeedSaleAsync(database, new Sale(), SaleDay, At(SaleDay, 12), (milk.Id, 1, RoundedPrice));

        var sale = Assert.Single(await GetSalesByDateAsync(database, SaleDay));

        Assert.Null(sale.PaymentMethod);
        Assert.Null(sale.PaidAmount);
    }

    [Fact]
    public async Task Returns_each_line_with_its_movement_product_code_name_quantity_and_amount()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", 6500);
        var oil = await SeedProductAsync(database, "Aceite Fino 1 L", RoundedPrice);
        var seeded = await SeedSaleAsync(
            database,
            new Sale { PaymentMethod = PaymentMethod.Cash },
            SaleDay,
            At(SaleDay, 12),
            (milk.Id, 2, 13000),
            (oil.Id, RoundedQuantity, RoundedAmount));
        var movements = await FindMovementsOfSaleAsync(database, seeded.Id);

        var sale = Assert.Single(await GetSalesByDateAsync(database, SaleDay));

        Assert.Equal(2, sale.Lines.Count);
        var milkLine = Assert.Single(sale.Lines, line => line.ProductId == milk.Id);
        Assert.Equal(movements.Single(movement => movement.ProductId == milk.Id).Id, milkLine.MovementId);
        Assert.Equal(milk.Code, milkLine.ProductCode);
        Assert.Equal("Leche entera 1 L", milkLine.ProductName);
        Assert.Equal(2, milkLine.Quantity);
        Assert.Equal(13000, milkLine.Amount);
        var oilLine = Assert.Single(sale.Lines, line => line.ProductId == oil.Id);
        Assert.Equal(movements.Single(movement => movement.ProductId == oil.Id).Id, oilLine.MovementId);
        Assert.Equal(oil.Code, oilLine.ProductCode);
        Assert.Equal("Aceite Fino 1 L", oilLine.ProductName);
        Assert.Equal(RoundedQuantity, oilLine.Quantity);
        Assert.Equal(RoundedAmount, oilLine.Amount);
    }

    [Fact]
    public async Task Returns_in_each_sale_only_the_lines_of_its_own_movements()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", 6500);
        var oil = await SeedProductAsync(database, "Aceite Fino 1 L", 20000);
        var bread = await SeedProductAsync(database, "Pan de batalla", 500);
        var cash = new Sale { PaymentMethod = PaymentMethod.Cash };
        var qr = new Sale { PaymentMethod = PaymentMethod.Qr };
        var first = await SeedSaleAsync(database, cash, SaleDay, At(SaleDay, 10), (milk.Id, 1, 6500));
        var second = await SeedSaleAsync(
            database, qr, SaleDay, At(SaleDay, 11), (oil.Id, 1, 20000), (bread.Id, 2, 1000));
        var firstMovements = await FindMovementsOfSaleAsync(database, first.Id);
        var secondMovements = await FindMovementsOfSaleAsync(database, second.Id);

        var sales = await GetSalesByDateAsync(database, SaleDay);

        var firstSale = Assert.Single(sales, sale => sale.Id == first.Id);
        Assert.Equal(
            firstMovements.Select(movement => movement.Id),
            firstSale.Lines.Select(line => line.MovementId).OrderBy(id => id));
        var secondSale = Assert.Single(sales, sale => sale.Id == second.Id);
        Assert.Equal(
            secondMovements.Select(movement => movement.Id),
            secondSale.Lines.Select(line => line.MovementId).OrderBy(id => id));
    }

    [Fact]
    public async Task Returns_the_total_as_the_sum_of_the_saved_line_amounts()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", 6500);
        var oil = await SeedProductAsync(database, "Aceite Fino 1 L", RoundedPrice);
        await SeedSaleAsync(
            database,
            new Sale { PaymentMethod = PaymentMethod.Cash },
            SaleDay,
            At(SaleDay, 12),
            (milk.Id, 2, 13000),
            (oil.Id, RoundedQuantity, RoundedAmount));

        var sale = Assert.Single(await GetSalesByDateAsync(database, SaleDay));

        Assert.Equal(16800, sale.Total);
    }

    [Fact]
    public async Task Keeps_the_saved_line_amount_and_total_after_the_product_price_changes()
    {
        using var database = new TestDatabase();
        var milk = await SeedProductAsync(database, "Leche entera 1 L", RoundedPrice);
        await SeedSaleAsync(
            database,
            new Sale { PaymentMethod = PaymentMethod.Cash },
            SaleDay,
            At(SaleDay, 12),
            (milk.Id, RoundedQuantity, RoundedAmount));
        await UpdateProductAsync(database, milk.Id, product => product.SalePrice = 2000);

        var sale = Assert.Single(await GetSalesByDateAsync(database, SaleDay));

        Assert.Equal(RoundedAmount, Assert.Single(sale.Lines).Amount);
        Assert.Equal(RoundedAmount, sale.Total);
    }

    // The wholesale product is the last one seeded, so the id after it belongs to no product.
    private static CreateSaleRequest RejectedRequest(
        string reason, int activeId, int deactivatedId, int wholesaleId)
    {
        var valid = Line(activeId, RoundedQuantity);
        return reason switch
        {
            "sale date after today" => NewRequest(valid) with { SaleDate = Today().AddDays(1) },
            "sale date more than one year before today" =>
                NewRequest(valid) with { SaleDate = Today().AddYears(-1).AddDays(-1) },
            "product that does not exist" => NewRequest(valid, Line(wholesaleId + 1)),
            "deactivated product" => NewRequest(valid, Line(deactivatedId)),
            "repeated product" => NewRequest(valid, Line(activeId)),
            "total above the maximum" => NewRequest(valid, Line(wholesaleId)),
            "QR payment with a paid amount" =>
                NewRequest(valid) with { PaymentMethod = PaymentMethod.Qr, PaidAmount = RoundedAmount },
            "paid amount lower than the total" => NewRequest(valid) with { PaidAmount = 1000 },
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Unknown rejection reason."),
        };
    }

    private static CreateSaleRequest NewRequest(params CreateSaleLineRequest[] lines) =>
        new()
        {
            SaleDate = Today().AddDays(-1),
            PaymentMethod = PaymentMethod.Cash,
            Lines = [.. lines],
        };

    private static CreateSaleLineRequest Line(int productId, int quantity = 1) =>
        new() { ProductId = productId, Quantity = quantity };

    private static DateOnly Today() => DateOnly.FromDateTime(DateTime.Now);

    private static async Task<SaleResponse> CreateSaleAsync(TestDatabase database, CreateSaleRequest request)
    {
        using var context = database.CreateContext();
        var service = new SaleService(context, NullLogger<SaleService>.Instance);
        return await service.CreateAsync(request);
    }

    private static async Task<Product> SeedProductAsync(
        TestDatabase database, string name, int salePrice, bool isActive = true)
    {
        using var context = database.CreateContext();
        var existing = await context.Products.CountAsync(TestContext.Current.CancellationToken);
        var product = new Product
        {
            Code = $"TMV{existing + 1:D5}",
            Name = name,
            SalePrice = salePrice,
            IsActive = isActive,
        };
        context.Products.Add(product);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return product;
    }

    private static async Task<InventoryMovement> SeedInboundAsync(TestDatabase database, int productId, int quantity)
    {
        using var context = database.CreateContext();
        var movement = new InventoryMovement
        {
            ProductId = productId,
            Type = MovementType.Inbound,
            Quantity = quantity,
            Amount = quantity * 750,
            MovementDate = new DateOnly(2026, 10, 1),
            CreatedAt = new DateTime(2026, 10, 1, 12, 0, 0, DateTimeKind.Utc),
        };
        context.Set<InventoryMovement>().Add(movement);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return movement;
    }

    private static async Task<Sale> FindSaleAsync(TestDatabase database, int id)
    {
        using var context = database.CreateContext();
        return await context.Set<Sale>().SingleAsync(
            sale => sale.Id == id,
            TestContext.Current.CancellationToken);
    }

    private static async Task<List<Sale>> FindAllSalesAsync(TestDatabase database)
    {
        using var context = database.CreateContext();
        return await context.Set<Sale>().ToListAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<List<InventoryMovement>> FindMovementsOfSaleAsync(TestDatabase database, int saleId)
    {
        using var context = database.CreateContext();
        return await context.Set<InventoryMovement>()
            .Where(movement => movement.SaleId == saleId)
            .OrderBy(movement => movement.Id)
            .ToListAsync(TestContext.Current.CancellationToken);
    }

    private static async Task<InventoryMovement> FindMovementAsync(TestDatabase database, int id)
    {
        using var context = database.CreateContext();
        return await context.Set<InventoryMovement>().SingleAsync(
            movement => movement.Id == id,
            TestContext.Current.CancellationToken);
    }

    private static DateTime At(DateOnly date, int hour, int minute = 0) =>
        date.ToDateTime(new TimeOnly(hour, minute), DateTimeKind.Utc);

    private static async Task<List<SaleResponse>> GetSalesByDateAsync(TestDatabase database, DateOnly date)
    {
        using var context = database.CreateContext();
        var service = new SaleService(context, NullLogger<SaleService>.Instance);
        return await service.GetByDateAsync(date);
    }

    private static Task<Sale> SeedSaleAsync(
        TestDatabase database, int productId, DateOnly saleDate, DateTime createdAt) =>
        SeedSaleAsync(
            database,
            new Sale { PaymentMethod = PaymentMethod.Cash },
            saleDate,
            createdAt,
            (productId, 1, RoundedPrice));

    private static async Task<Sale> SeedSaleAsync(
        TestDatabase database,
        Sale sale,
        DateOnly saleDate,
        DateTime createdAt,
        params (int ProductId, int Quantity, int Amount)[] lines)
    {
        using var context = database.CreateContext();
        context.Set<Sale>().Add(sale);
        foreach (var line in lines)
        {
            context.Set<InventoryMovement>().Add(new InventoryMovement
            {
                ProductId = line.ProductId,
                Sale = sale,
                Type = MovementType.Outbound,
                Quantity = line.Quantity,
                Amount = line.Amount,
                MovementDate = saleDate,
                CreatedAt = createdAt,
                UpdatedAt = createdAt,
            });
        }

        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
        return sale;
    }

    private static async Task UpdateProductAsync(TestDatabase database, int productId, Action<Product> change)
    {
        using var context = database.CreateContext();
        var product = await context.Products.SingleAsync(
            candidate => candidate.Id == productId,
            TestContext.Current.CancellationToken);
        change(product);
        await context.SaveChangesAsync(TestContext.Current.CancellationToken);
    }
}
