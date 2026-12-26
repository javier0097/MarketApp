using MarketApp.Api.Dtos.Requests;
using MarketApp.Api.Services.Interfaces;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;

namespace MarketApp.Api.Controllers;

[ApiController]
[Route("api/opening-balances")]
public class OpeningBalancesController(IOpeningBalanceService openingBalanceService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetByDate([FromQuery, Required(ErrorMessage = "Indique la fecha.")] DateOnly? date)
    {
        var balance = await openingBalanceService.GetByDateAsync(date!.Value);
        return Ok(balance);
    }

    [HttpPut]
    public async Task<IActionResult> Save(SaveOpeningBalanceRequest request)
    {
        var balance = await openingBalanceService.SaveAsync(request);
        return Ok(balance);
    }
}
