namespace CryptoSnap.Models;

public class PortfolioEntry
{
    public int Id { get; set; }
    public int SnapshotId { get; set; }
    public Snapshot Snapshot { get; set; } = null!;
    public string Symbol { get; set; } = string.Empty;
    public decimal Amount { get; set; }
    public decimal PriceUsd { get; set; }
    public decimal PriceHuf { get; set; }
    public decimal ValueUsd { get; set; }
    public decimal ValueHuf { get; set; }
}
