namespace CryptoSnap.Models;

public class CoinPrice
{
    public string Symbol { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public decimal PriceUsd { get; set; }
    public DateTime FetchedAt { get; set; }
}
