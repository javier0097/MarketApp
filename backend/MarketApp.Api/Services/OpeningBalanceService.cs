using MarketApp.Api.Data;
using MarketApp.Api.Dtos.Requests;
using MarketApp.Api.Dtos.Responses;
using MarketApp.Api.Entities;
using MarketApp.Api.Helpers;
using MarketApp.Api.Services.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace MarketApp.Api.Services;

public class OpeningBalanceService(MarketAppDbContext db, ILogger<OpeningBalanceService> logger) : IOpeningBalanceService
{
    public async Task<OpeningBalanceResponse> GetByDateAsync(DateOnly date)
    {
        MovementDateHelper.ValidateNotAfterToday(date, nameof(OpeningBalance.Date));

        var amount = await db.OpeningBalances
            .Where(b => b.Date == date)
            .Select(b => (int?)b.Amount)
            .FirstOrDefaultAsync();

        return new OpeningBalanceResponse(date, amount);
    }

    public async Task<OpeningBalanceResponse> SaveAsync(SaveOpeningBalanceRequest request)
    {
        var date = request.Date!.Value;
        MovementDateHelper.ValidateNotAfterToday(date, nameof(SaveOpeningBalanceRequest.Date));

        var now = DateTime.UtcNow;
        var balance = await db.OpeningBalances.FirstOrDefaultAsync(b => b.Date == date);
        var oldAmount = balance?.Amount;
        if (balance is null)
        {
            balance = new OpeningBalance { Date = date, CreatedAt = now };
            db.OpeningBalances.Add(balance);
        }

        balance.Amount = request.Amount!.Value;
        balance.UpdatedAt = now;
        await db.SaveChangesAsync();
        logger.LogInformation(
            "Opening balance {OpeningBalanceId} saved: {Date} {OldAmount} -> {Amount}", balance.Id, date, oldAmount, balance.Amount);

        return new OpeningBalanceResponse(date, balance.Amount);
    }
}
