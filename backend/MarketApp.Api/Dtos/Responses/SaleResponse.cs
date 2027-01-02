using MarketApp.Api.Enums;

namespace MarketApp.Api.Dtos.Responses;

public record SaleResponse(
    int Id,
    DateOnly SaleDate,
    DateTime CreatedAt,
    PaymentMethod? PaymentMethod,
    int? PaidAmount,
    string? Note,
    int Total,
    bool IsVoided,
    List<SaleLineResponse> Lines);
