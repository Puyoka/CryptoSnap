using CryptoSnap.Models;

namespace CryptoSnap.Interfaces;

public interface IPortfolioService
{
    Task<IReadOnlyList<PortfolioEntry>> BuildPortfolioAsync(CancellationToken cancellationToken = default);
}
