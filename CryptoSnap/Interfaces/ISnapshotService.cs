using CryptoSnap.Models;

namespace CryptoSnap.Interfaces;

public interface ISnapshotService
{
    Task<Snapshot> SaveSnapshotAsync(IReadOnlyList<PortfolioEntry> entries, ExchangeRate rate, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Snapshot>> GetSnapshotsAsync(CancellationToken cancellationToken = default);
    Task<Snapshot?> GetLatestSnapshotAsync(CancellationToken cancellationToken = default);
}
