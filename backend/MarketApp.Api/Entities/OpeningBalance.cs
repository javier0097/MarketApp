namespace MarketApp.Api.Entities;

public class OpeningBalance
{
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public int Amount { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}
