using CryptoSnap.Interfaces;
using CryptoSnap.Models;

namespace CryptoSnap.Services;

public class DailyReportService : IDailyReportService
{
    public string GenerateReport(
        IReadOnlyList<PortfolioEntry> entries,
        ExchangeRate rate,
        IReadOnlyDictionary<string, decimal>? previousPrices = null)
        => throw new NotImplementedException();
}
