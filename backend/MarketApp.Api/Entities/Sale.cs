using MarketApp.Api.Enums;

namespace MarketApp.Api.Entities;

public class Sale
{
    public int Id { get; set; }

    // Null only for the sales recorded before this table existed, which kept no payment data
    public PaymentMethod? PaymentMethod { get; set; }
    public int? PaidAmount { get; set; }
    public string? Note { get; set; }
}
