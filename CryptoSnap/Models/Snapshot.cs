namespace CryptoSnap.Models;

public class Snapshot
{
    public int Id { get; set; }
    public DateTime CreatedAt { get; set; }
    public decimal TotalValueUsd { get; set; }
    public decimal TotalValueHuf { get; set; }
    public decimal UsdHufRate { get; set; }
    public List<PortfolioEntry> Entries { get; set; } = [];
}
