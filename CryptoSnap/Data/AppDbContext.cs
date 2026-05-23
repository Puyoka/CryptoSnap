using CryptoSnap.Models;
using Microsoft.EntityFrameworkCore;

namespace CryptoSnap.Data;

public class AppDbContext : DbContext
{
    public DbSet<Snapshot> Snapshots { get; set; }
    public DbSet<PortfolioEntry> PortfolioEntries { get; set; }

    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<Snapshot>(entity =>
        {
            entity.HasKey(s => s.Id);
            entity.Property(s => s.CreatedAt).IsRequired();
            entity.HasMany(s => s.Entries)
                  .WithOne(e => e.Snapshot)
                  .HasForeignKey(e => e.SnapshotId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<PortfolioEntry>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.Property(e => e.Symbol).IsRequired().HasMaxLength(16);
        });
    }
}
