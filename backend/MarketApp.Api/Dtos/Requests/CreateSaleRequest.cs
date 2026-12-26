using MarketApp.Api.Enums;
using System.ComponentModel.DataAnnotations;

namespace MarketApp.Api.Dtos.Requests;

public record CreateSaleRequest
{
    [Required(ErrorMessage = "Ingrese la fecha de la venta.")]
    public DateOnly? SaleDate { get; init; }

    [Required(ErrorMessage = "Indique el medio de pago.")]
    [EnumDataType(typeof(PaymentMethod), ErrorMessage = "Indique el medio de pago.")]
    public PaymentMethod? PaymentMethod { get; init; }

    [Range(10, 99999990, ErrorMessage = "El monto pagado debe estar entre Bs 0,01 y Bs 99.999,99.")]
    public int? PaidAmount { get; init; }

    [MaxLength(500, ErrorMessage = "La nota no puede tener más de 500 caracteres.")]
    public string? Note { get; init; }

    [Required(ErrorMessage = "Agregue al menos un producto a la venta.")]
    [MinLength(1, ErrorMessage = "Agregue al menos un producto a la venta.")]
    public List<CreateSaleLineRequest>? Lines { get; init; }
}
