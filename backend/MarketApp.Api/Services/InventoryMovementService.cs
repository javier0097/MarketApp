using MarketApp.Api.Data;
using MarketApp.Api.Dtos.Requests;
using MarketApp.Api.Dtos.Responses;
using MarketApp.Api.Entities;
using MarketApp.Api.Enums;
using MarketApp.Api.Exceptions;
using MarketApp.Api.Helpers;
using MarketApp.Api.Queries;
using MarketApp.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MarketApp.Api.Services;

public class InventoryMovementService(MarketAppDbContext db, ILogger<InventoryMovementService> logger) : IInventoryMovementService
{
    private const int MaxQuantity = 99999;
    private const long MaxAmount = 99999990;

    public async Task<InboundMovementResponse> CreateInboundAsync(CreateInboundMovementRequest request)
    {
        var productId = request.ProductId!.Value;
        if (!await db.Products.AnyAsync(p => p.Id == productId))
        {
            throw new FieldValidationException(nameof(CreateInboundMovementRequest.ProductId), "El producto no existe.");
        }

        var movementDate = request.MovementDate!.Value;
        MovementDateHelper.ValidateNotAfterToday(movementDate, nameof(CreateInboundMovementRequest.MovementDate));
        MovementDateHelper.ValidateNotOlderThanOneYear(movementDate, nameof(CreateInboundMovementRequest.MovementDate));

        var now = DateTime.UtcNow;
        var movement = new InventoryMovement
        {
            ProductId = productId,
            Type = MovementType.Inbound,
            Quantity = request.Quantity!.Value,
            Amount = request.TotalCost!.Value,
            MovementDate = movementDate,
            CreatedAt = now,
            UpdatedAt = now,
            Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim(),
        };

        db.InventoryMovements.Add(movement);
        await db.SaveChangesAsync();
        logger.LogInformation(
            "Inbound movement {MovementId} created: product {ProductId} {Quantity} {TotalCost} {MovementDate} {Note}",
            movement.Id, movement.ProductId, movement.Quantity, movement.Amount, movement.MovementDate, movement.Note);

        return new InboundMovementResponse(
            movement.Id, movement.ProductId, movement.Quantity, movement.Amount, movement.MovementDate, movement.Note, movement.CreatedAt);
    }

    public async Task<InboundMovementResponse> UpdateInboundAsync(int id, UpdateInboundMovementRequest request)
    {
        var movement = await db.InventoryMovements.FirstOrDefaultAsync(m => m.Id == id && m.Type == MovementType.Inbound)
            ?? throw new NotFoundException("El ingreso no existe.");
        if (movement.SplitFromMovementId is not null)
        {
            throw new NotFoundException("Este ingreso es parte de un fraccionamiento y no se puede editar.");
        }

        var movementDate = request.MovementDate!.Value;
        MovementDateHelper.ValidateNotAfterToday(movementDate, nameof(UpdateInboundMovementRequest.MovementDate));
        // An old inbound must stay correctable without moving its date
        if (movementDate != movement.MovementDate)
        {
            MovementDateHelper.ValidateNotOlderThanOneYear(movementDate, nameof(UpdateInboundMovementRequest.MovementDate));
        }

        var (oldQuantity, oldAmount, oldMovementDate, oldNote) = (movement.Quantity, movement.Amount, movement.MovementDate, movement.Note);
        movement.Quantity = request.Quantity!.Value;
        movement.Amount = request.TotalCost!.Value;
        movement.MovementDate = movementDate;
        movement.Note = string.IsNullOrWhiteSpace(request.Note) ? null : request.Note.Trim();
        movement.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        logger.LogInformation(
            "Inbound movement {MovementId} updated: {OldQuantity} {OldTotalCost} {OldMovementDate} {OldNote} -> {Quantity} {TotalCost} {MovementDate} {Note}",
            movement.Id, oldQuantity, oldAmount, oldMovementDate, oldNote, movement.Quantity, movement.Amount, movement.MovementDate, movement.Note);

        return new InboundMovementResponse(
            movement.Id, movement.ProductId, movement.Quantity, movement.Amount, movement.MovementDate, movement.Note, movement.CreatedAt);
    }

    public async Task<SplitResponse> CreateSplitAsync(CreateSplitRequest request)
    {
        var packageProduct = await GetSplittableProductAsync(request.PackageProductId!.Value, nameof(CreateSplitRequest.PackageProductId));
        var unitProduct = await GetSplittableProductAsync(request.UnitProductId!.Value, nameof(CreateSplitRequest.UnitProductId));
        if (unitProduct.Id == packageProduct.Id)
        {
            throw new FieldValidationException(nameof(CreateSplitRequest.UnitProductId), "El producto suelto debe ser distinto del paquete.");
        }

        var packageQuantity = request.PackageQuantity!.Value;
        var unitQuantity = packageQuantity * request.UnitsPerPackage!.Value;
        if (unitQuantity > MaxQuantity)
        {
            throw new FieldValidationException(
                nameof(CreateSplitRequest.UnitsPerPackage), "El fraccionamiento no puede sumar más de 99.999 unidades.");
        }

        var lastInbound = await db.InventoryMovements
            .InboundsNewestFirst(packageProduct.Id)
            .Select(m => new { m.Quantity, m.Amount })
            .FirstOrDefaultAsync();
        var cost = lastInbound is null ? 0 : SplitHelper.PackagesCost(lastInbound.Amount, lastInbound.Quantity, packageQuantity);
        if (cost > MaxAmount)
        {
            throw new FieldValidationException(
                nameof(CreateSplitRequest.PackageQuantity),
                $"El costo de los paquetes que abre no puede superar {MoneyHelper.Format(MaxAmount)}.");
        }

        var today = DateOnly.FromDateTime(DateTime.Now);
        var now = DateTime.UtcNow;
        var packages = new InventoryMovement
        {
            ProductId = packageProduct.Id,
            Type = MovementType.Outbound,
            Quantity = packageQuantity,
            Amount = (int)cost,
            MovementDate = today,
            CreatedAt = now,
            UpdatedAt = now,
        };
        var units = new InventoryMovement
        {
            ProductId = unitProduct.Id,
            SplitFromMovement = packages,
            Type = MovementType.Inbound,
            Quantity = unitQuantity,
            Amount = (int)cost,
            MovementDate = today,
            CreatedAt = now,
            UpdatedAt = now,
        };

        db.InventoryMovements.AddRange(packages, units);
        await db.SaveChangesAsync();
        logger.LogInformation(
            "Split created: outbound {PackagesMovementId} of {PackageQuantity} of product {PackageProductId} into inbound {UnitsMovementId} of {UnitQuantity} of product {UnitProductId}, cost {Amount}",
            packages.Id, packages.Quantity, packages.ProductId, units.Id, units.Quantity, units.ProductId, cost);

        return new SplitResponse(
            new InventoryMovementResponse(
                packages.Id, packageProduct.Id, packageProduct.Code, packageProduct.Name, packages.Type, IsSplit: true, IsVoided: false,
                packages.Quantity, packages.Amount, packages.MovementDate, packages.Note, packages.CreatedAt),
            new InventoryMovementResponse(
                units.Id, unitProduct.Id, unitProduct.Code, unitProduct.Name, units.Type, IsSplit: true, IsVoided: false,
                units.Quantity, units.Amount, units.MovementDate, units.Note, units.CreatedAt));
    }

    public Task<List<InventoryMovementResponse>> GetAllAsync() =>
        db.InventoryMovements
            .OrderByDescending(m => m.CreatedAt)
            .Select(m => new InventoryMovementResponse(
                m.Id, m.ProductId, m.Product.Code, m.Product.Name, m.Type,
                m.SplitFromMovementId != null || db.InventoryMovements.Any(units => units.SplitFromMovementId == m.Id),
                m.IsVoided, m.Quantity, m.Amount, m.MovementDate, m.Note, m.CreatedAt))
            .ToListAsync();

    public async Task<InventoryMovementResponse> GetByIdAsync(int id) =>
        await db.InventoryMovements
            .Where(m => m.Id == id)
            .Select(m => new InventoryMovementResponse(
                m.Id, m.ProductId, m.Product.Code, m.Product.Name, m.Type,
                m.SplitFromMovementId != null || db.InventoryMovements.Any(units => units.SplitFromMovementId == m.Id),
                m.IsVoided, m.Quantity, m.Amount, m.MovementDate, m.Note, m.CreatedAt))
            .FirstOrDefaultAsync() ?? throw new NotFoundException("El movimiento no existe.");

    public async Task<StockSummaryResponse> GetStockSummaryAsync(int productId)
    {
        if (!await db.Products.AnyAsync(p => p.Id == productId))
        {
            throw new NotFoundException("El producto no existe.");
        }

        var stock = await db.InventoryMovements
            .Where(m => m.ProductId == productId)
            .SumAsync(InventoryMovementQueries.StockQuantity);

        var lastInbound = await db.InventoryMovements
            .InboundsNewestFirst(productId)
            .Select(m => new { m.Quantity, m.Amount, m.MovementDate })
            .FirstOrDefaultAsync();

        return new StockSummaryResponse(stock, lastInbound?.Quantity, lastInbound?.Amount, lastInbound?.MovementDate);
    }

    private async Task<Product> GetSplittableProductAsync(int productId, string field)
    {
        var product = await db.Products.FirstOrDefaultAsync(p => p.Id == productId)
            ?? throw new FieldValidationException(field, "El producto no existe.");
        if (!product.IsActive)
        {
            throw new FieldValidationException(field, $"{product.Name} está desactivado y no se puede fraccionar.");
        }

        return product;
    }
}
