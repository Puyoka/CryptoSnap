using CryptoSnap.Models;

namespace CryptoSnap.Interfaces;

public interface IDailyReportService
{
    string GenerateReport(
        IReadOnlyList<PortfolioEntry> entries,
        ExchangeRate rate,
        IReadOnlyDictionary<string, decimal>? previousPrices = null);
}
