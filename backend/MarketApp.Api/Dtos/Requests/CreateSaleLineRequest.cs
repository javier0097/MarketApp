using System.ComponentModel.DataAnnotations;

namespace MarketApp.Api.Dtos.Requests;

public record CreateSaleLineRequest
{
    [Required(ErrorMessage = "Falta el producto.")]
    public int? ProductId { get; init; }

    [Required(ErrorMessage = "Ingrese la cantidad.")]
    [Range(1, 99999, ErrorMessage = "La cantidad debe estar entre 1 y 99.999.")]
    public int? Quantity { get; init; }
}
