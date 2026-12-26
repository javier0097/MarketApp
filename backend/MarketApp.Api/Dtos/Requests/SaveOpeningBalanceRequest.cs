using System.ComponentModel.DataAnnotations;

namespace MarketApp.Api.Dtos.Requests;

public record SaveOpeningBalanceRequest
{
    [Required(ErrorMessage = "Indique la fecha.")]
    public DateOnly? Date { get; init; }

    [Required(ErrorMessage = "Ingrese el saldo inicial.")]
    [Range(0, 99999990, ErrorMessage = "El saldo inicial debe estar entre Bs 0,00 y Bs 99.999,99.")]
    public int? Amount { get; init; }
}
