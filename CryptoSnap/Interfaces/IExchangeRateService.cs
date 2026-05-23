using CryptoSnap.Models;

namespace CryptoSnap.Interfaces;

public interface IExchangeRateService
{
    Task<ExchangeRate> GetUsdToHufRateAsync(CancellationToken cancellationToken = default);
}
