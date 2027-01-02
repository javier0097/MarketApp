using MarketApp.Api.Dtos.Requests;
using MarketApp.Api.Dtos.Responses;

namespace MarketApp.Api.Services.Interfaces;

public interface ISaleService
{
    Task<List<SaleResponse>> GetByDateAsync(DateOnly date);
    Task<SaleResponse> CreateAsync(CreateSaleRequest request);
    Task<SaleResponse> VoidAsync(int id);
}
