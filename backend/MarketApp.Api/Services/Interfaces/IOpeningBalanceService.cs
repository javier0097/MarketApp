using MarketApp.Api.Dtos.Requests;
using MarketApp.Api.Dtos.Responses;

namespace MarketApp.Api.Services.Interfaces;

public interface IOpeningBalanceService
{
    Task<OpeningBalanceResponse> GetByDateAsync(DateOnly date);
    Task<OpeningBalanceResponse> SaveAsync(SaveOpeningBalanceRequest request);
}
