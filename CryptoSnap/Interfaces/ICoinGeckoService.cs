using CryptoSnap.Models;

namespace CryptoSnap.Interfaces;

public interface ICoinGeckoService
{
    Task<IReadOnlyList<CoinPrice>> GetPricesAsync(IEnumerable<string> coinIds, CancellationToken cancellationToken = default);
}
