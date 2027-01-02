using MarketApp.Api.Dtos.Requests;
using MarketApp.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace MarketApp.Api.Controllers;

[ApiController]
[Route("api/sales")]
public class SalesController(ISaleService saleService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetByDate([FromQuery, Required(ErrorMessage = "Indique la fecha.")] DateOnly? date)
    {
        var sales = await saleService.GetByDateAsync(date!.Value);
        return Ok(sales);
    }

    [HttpPost]
    public async Task<IActionResult> Create(CreateSaleRequest request)
    {
        var sale = await saleService.CreateAsync(request);
        return StatusCode(StatusCodes.Status201Created, sale);
    }

    [HttpPost("{id:int}/void")]
    public async Task<IActionResult> Void(int id)
    {
        var sale = await saleService.VoidAsync(id);
        return Ok(sale);
    }
}
