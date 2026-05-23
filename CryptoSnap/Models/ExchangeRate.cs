namespace CryptoSnap.Models;

public class ExchangeRate
{
    public string BaseCurrency { get; set; } = string.Empty;
    public string TargetCurrency { get; set; } = string.Empty;
    public decimal Rate { get; set; }
    public DateTime FetchedAt { get; set; }
}
