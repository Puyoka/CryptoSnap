using CryptoSnap.Data;
using CryptoSnap.Interfaces;
using CryptoSnap.Models;
using Microsoft.EntityFrameworkCore;

namespace CryptoSnap.Services;

public class SnapshotService : ISnapshotService
{
    private readonly AppDbContext _dbContext;

    public SnapshotService(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<Snapshot> SaveSnapshotAsync(
        IReadOnlyList<PortfolioEntry> entries,
        ExchangeRate rate,
        CancellationToken cancellationToken = default)
    {
        var snapshot = new Snapshot
        {
            CreatedAt     = DateTime.UtcNow,
            UsdHufRate    = rate.Rate,
            TotalValueUsd = entries.Sum(e => e.ValueUsd),
            TotalValueHuf = entries.Sum(e => e.ValueHuf),
            Entries       = entries.Select(e => new PortfolioEntry
            {
                Symbol   = e.Symbol,
                Amount   = e.Amount,
                PriceUsd = e.PriceUsd,
                PriceHuf = e.PriceHuf,
                ValueUsd = e.ValueUsd,
                ValueHuf = e.ValueHuf,
            }).ToList(),
        };

        await _dbContext.Snapshots.AddAsync(snapshot, cancellationToken);
        await _dbContext.SaveChangesAsync(cancellationToken);

        return snapshot;
    }

    public async Task<IReadOnlyList<Snapshot>> GetSnapshotsAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Snapshots
            .Include(s => s.Entries)
            .OrderByDescending(s => s.CreatedAt)
            .ToListAsync(cancellationToken);
    }

    public async Task<Snapshot?> GetLatestSnapshotAsync(CancellationToken cancellationToken = default)
    {
        return await _dbContext.Snapshots
            .Include(s => s.Entries)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
