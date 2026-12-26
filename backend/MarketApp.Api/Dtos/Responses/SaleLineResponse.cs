namespace MarketApp.Api.Dtos.Responses;

public record SaleLineResponse(int MovementId, int ProductId, string ProductCode, string ProductName, int Quantity, int Amount);
