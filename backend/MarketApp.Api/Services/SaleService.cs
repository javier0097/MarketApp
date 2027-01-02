using MarketApp.Api.Data;
using MarketApp.Api.Dtos.Requests;
using MarketApp.Api.Dtos.Responses;
using MarketApp.Api.Entities;
using MarketApp.Api.Enums;
using MarketApp.Api.Exceptions;
using MarketApp.Api.Helpers;
using MarketApp.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MarketApp.Api.Services;

public class SaleService(MarketAppDbContext db, ILogger<SaleService> logger) : ISaleService
{
    private const long MaxTotal = 99999990;

    public async Task<List<SaleResponse>> GetByDateAsync(DateOnly date)
    {
        var movements = await db.InventoryMovements
            .Where(m => m.SaleId != null && m.MovementDate == date)
            .Select(m => new
            {
                SaleId = m.SaleId!.Value,
                m.Sale!.PaymentMethod,
                m.Sale.PaidAmount,
                SaleNote = m.Sale.Note,
                m.Id,
                m.ProductId,
                m.Product.Code,
                m.Product.Name,
                m.Quantity,
                m.Amount,
                m.IsVoided,
                m.CreatedAt,
            })
            .ToListAsync();

        return movements
            .GroupBy(m => m.SaleId)
            .Select(sale =>
            {
                var first = sale.First();
                return new SaleResponse(
                    sale.Key, date, sale.Min(m => m.CreatedAt), first.PaymentMethod, first.PaidAmount, first.SaleNote, sale.Sum(m => m.Amount),
                    sale.All(m => m.IsVoided),
                    sale.OrderBy(m => m.Id)
                        .Select(m => new SaleLineResponse(m.Id, m.ProductId, m.Code, m.Name, m.Quantity, m.Amount))
                        .ToList());
            })
            .OrderByDescending(s => s.CreatedAt)
            .ThenByDescending(s => s.Id)
            .ToList();
    }

    public async Task<SaleResponse> CreateAsync(CreateSaleRequest request)
    {
        var saleDate = request.SaleDate!.Value;
        MovementDateHelper.ValidateNotAfterToday(saleDate, nameof(CreateSaleRequest.SaleDate));
        MovementDateHelper.ValidateNotOlderThanOneYear(saleDate, nameof(CreateSaleRequest.SaleDate));

        var lines = request.Lines!;
        var products = await GetSellableProductsAsync(lines);

        var amounts = lines
            .Select(line => SaleHelper.LineAmount(products[line.ProductId!.Value].SalePrice, line.Quantity!.Value))
            .ToList();
        var total = amounts.Sum();
        if (total > MaxTotal)
        {
            throw new FieldValidationException("total", $"El total de la venta no puede superar {MoneyHelper.Format(MaxTotal)}.");
        }

        var paymentMethod = request.PaymentMethod!.Value;
        ValidatePaidAmount(paymentMethod, request.PaidAmount, total);

        var now = DateTime.UtcNow;
        var sale = new Sale
        {
            PaymentMethod = paymentMethod,
            PaidAmount = request.PaidAmount,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
        };
        var movements = lines
            .Select((line, i) => new InventoryMovement
            {
                ProductId = line.ProductId!.Value,
                Sale = sale,
                Type = MovementType.Outbound,
                Quantity = line.Quantity!.Value,
                Amount = (int)amounts[i],
                MovementDate = saleDate,
                CreatedAt = now,
                UpdatedAt = now,
            })
            .ToList();

        db.Sales.Add(sale);
        db.InventoryMovements.AddRange(movements);
        await db.SaveChangesAsync();
        logger.LogInformation(
            "Sale {SaleId} created: {SaleDate} {PaymentMethod} {PaidAmount} {Total} {Note} {@Lines}",
            sale.Id, saleDate, paymentMethod, sale.PaidAmount, total, sale.Note,
            movements.Select(m => new { m.Id, m.ProductId, m.Quantity, m.Amount }));

        return new SaleResponse(
            sale.Id, saleDate, now, paymentMethod, sale.PaidAmount, sale.Note, (int)total, IsVoided: false,
            movements
                .Select(m => new SaleLineResponse(
                    m.Id, m.ProductId, products[m.ProductId].Code, products[m.ProductId].Name, m.Quantity, m.Amount))
                .ToList());
    }

    public async Task<SaleResponse> VoidAsync(int id)
    {
        var movements = await db.InventoryMovements
            .Include(m => m.Sale)
            .Include(m => m.Product)
            .Where(m => m.SaleId == id)
            .OrderBy(m => m.Id)
            .ToListAsync();
        if (movements.Count == 0)
        {
            throw new NotFoundException("La venta no existe.");
        }

        if (movements.All(m => m.IsVoided))
        {
            throw new NotFoundException("Esta venta ya está anulada.");
        }

        var now = DateTime.UtcNow;
        foreach (var movement in movements)
        {
            movement.IsVoided = true;
            movement.UpdatedAt = now;
        }

        await db.SaveChangesAsync();

        var first = movements[0];
        var sale = first.Sale!;
        var total = movements.Sum(m => m.Amount);
        logger.LogInformation(
            "Sale {SaleId} voided: {SaleDate} {Total} {@Lines}",
            id, first.MovementDate, total, movements.Select(m => new { m.Id, m.ProductId, m.Quantity, m.Amount }));

        return new SaleResponse(
            id, first.MovementDate, first.CreatedAt, sale.PaymentMethod, sale.PaidAmount, sale.Note, total, IsVoided: true,
            movements
                .Select(m => new SaleLineResponse(m.Id, m.ProductId, m.Product.Code, m.Product.Name, m.Quantity, m.Amount))
                .ToList());
    }

    private async Task<Dictionary<int, Product>> GetSellableProductsAsync(List<CreateSaleLineRequest> lines)
    {
        var productIds = lines.Select(line => line.ProductId!.Value).ToList();
        var products = await db.Products.Where(p => productIds.Contains(p.Id)).ToDictionaryAsync(p => p.Id);

        var seen = new HashSet<int>();
        for (var i = 0; i < lines.Count; i++)
        {
            // Written as the frontend sends it; the error handler only lowercases the first letter
            var field = $"lines[{i}].productId";
            var productId = lines[i].ProductId!.Value;
            if (!products.TryGetValue(productId, out var product))
            {
                throw new FieldValidationException(field, "El producto no existe.");
            }

            if (!product.IsActive)
            {
                throw new FieldValidationException(field, $"{product.Name} está desactivado y no se puede vender.");
            }

            if (!seen.Add(productId))
            {
                throw new FieldValidationException(field, $"{product.Name} ya está en la venta. Cambie la cantidad en su primera línea.");
            }
        }

        return products;
    }

    private static void ValidatePaidAmount(PaymentMethod paymentMethod, int? paidAmount, long total)
    {
        if (paidAmount is null)
        {
            return;
        }

        if (paymentMethod == PaymentMethod.Qr)
        {
            throw new FieldValidationException(nameof(CreateSaleRequest.PaidAmount), "Con pago por QR no se registra el monto pagado.");
        }

        if (paidAmount < total)
        {
            throw new FieldValidationException(
                nameof(CreateSaleRequest.PaidAmount),
                $"El monto pagado no cubre el total. Faltan {MoneyHelper.Format(total - paidAmount.Value)}.");
        }
    }
}
