using MarketApp.Api.Dtos.Requests;
using MarketApp.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace MarketApp.Api.Controllers;

[ApiController]
[Route("api/inventory-movements")]
public class InventoryMovementsController(IInventoryMovementService inventoryMovementService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        var movements = await inventoryMovementService.GetAllAsync();
        return Ok(movements);
    }

    [HttpGet("{id:int}")]
    public async Task<IActionResult> GetById(int id)
    {
        var movement = await inventoryMovementService.GetByIdAsync(id);
        return Ok(movement);
    }

    [HttpPost("inbound")]
    public async Task<IActionResult> CreateInbound(CreateInboundMovementRequest request)
    {
        var movement = await inventoryMovementService.CreateInboundAsync(request);
        return StatusCode(StatusCodes.Status201Created, movement);
    }

    [HttpPut("{id:int}/inbound")]
    public async Task<IActionResult> UpdateInbound(int id, UpdateInboundMovementRequest request)
    {
        var movement = await inventoryMovementService.UpdateInboundAsync(id, request);
        return Ok(movement);
    }

    [HttpPost("split")]
    public async Task<IActionResult> CreateSplit(CreateSplitRequest request)
    {
        var split = await inventoryMovementService.CreateSplitAsync(request);
        return StatusCode(StatusCodes.Status201Created, split);
    }

    [HttpGet("stock-summary")]
    public async Task<IActionResult> GetStockSummary(int productId)
    {
        var summary = await inventoryMovementService.GetStockSummaryAsync(productId);
        return Ok(summary);
    }
}
