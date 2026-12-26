using System.ComponentModel.DataAnnotations;

namespace MarketApp.Api.Dtos.Requests;

public record CreateSplitRequest
{
    [Required(ErrorMessage = "Falta el paquete. Búsquelo por nombre o código, o escanee su código de barras.")]
    public int? PackageProductId { get; init; }

    [Required(ErrorMessage = "Ingrese cuántos paquetes abre.")]
    [Range(1, 1000, ErrorMessage = "La cantidad de paquetes debe estar entre 1 y 1.000.")]
    public int? PackageQuantity { get; init; }

    [Required(ErrorMessage = "Falta el producto suelto. Búsquelo por nombre o código, o escanee su código de barras.")]
    public int? UnitProductId { get; init; }

    [Required(ErrorMessage = "Ingrese cuántas unidades trae cada paquete.")]
    [Range(2, 10000, ErrorMessage = "Las unidades por paquete deben estar entre 2 y 10.000.")]
    public int? UnitsPerPackage { get; init; }
}
