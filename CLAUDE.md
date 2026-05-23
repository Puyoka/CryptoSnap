# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Commands

```bash
# Build
dotnet build

# Run (from solution root)
dotnet run --project CryptoSnap/CryptoSnap.csproj

# Tests
dotnet test
dotnet test --filter "FullyQualifiedName~ClassName"   # single test class

# EF Core migrations (run from CryptoSnap/ directory)
dotnet ef migrations add <MigrationName>
dotnet ef database update
```

## Architecture

CryptoSnap is a .NET 10 console app that fetches live crypto prices, converts them to HUF, manages a portfolio, saves SQLite snapshots, and exports to CSV/Excel/PDF.

### Data flow

```
appsettings.json (Portfolio holdings)
        │
        ▼
PortfolioService.BuildPortfolioAsync()
    ├── ICoinGeckoService.GetPricesAsync()   ─── parallel (Task.WhenAll)
    └── IExchangeRateService.GetUsdToHufRateAsync()
        │
        ▼
List<PortfolioEntry>  →  ISnapshotService.SaveSnapshotAsync()  →  SQLite (AppDbContext)
                                                                        │
                                                              ExcelExporter / PdfExporter
```

### Key design decisions

**Two symbol spaces**: CoinGecko uses lowercase IDs (`bitcoin`, `ethereum`, `solana`); the rest of the app uses uppercase ticker symbols (`BTC`, `ETH`, `SOL`). The mappings live in `CoinGeckoService.KnownCoins` (ID→Symbol) and `PortfolioService.SymbolToId` (Symbol→ID). Adding a new coin requires updating both dictionaries.

**Portfolio configuration**: Holdings are read from `appsettings.json` under the `"Portfolio"` key as a flat `Dictionary<string, decimal>` (symbol → amount). DI registration: `services.Configure<Dictionary<string, decimal>>(config.GetSection("Portfolio"))`. `PortfolioService` receives this as `IOptions<Dictionary<string, decimal>>`.

**HTTP clients**: All services use `IHttpClientFactory` (never `new HttpClient()`). `CoinGeckoService` wraps every request in a static Polly `ResiliencePipeline` that retries up to 4 times on HTTP 429, with exponential backoff + jitter (base delay 2 s).

**Persistence**: `AppDbContext` (EF Core 10 + SQLite) exposes `Snapshots` and `PortfolioEntries`. `SnapshotService` is the only class that touches the DB. `ExcelExporter` and `PdfExporter` operate on `Snapshot` objects from the DB or directly from memory.

### Packages

| Package | Purpose |
|---|---|
| `Microsoft.EntityFrameworkCore.Sqlite` 10.0.0 | SQLite persistence |
| `Microsoft.Extensions.Http` 10.0.8 | `IHttpClientFactory` |
| `Polly` 8.6.6 | Retry pipeline on 429 |
| `System.Security.Cryptography.Xml` 10.0.8 | Pinned to override vulnerable transitive dep from EF Tools |

### External APIs

| API | Endpoint | Notes |
|---|---|---|
| CoinGecko (free) | `GET /api/v3/simple/price?ids=...&vs_currencies=usd` | 10–30 req/min rate limit; retry handled by Polly |
| Frankfurter | `GET https://api.frankfurter.dev/v2/rate/USD/HUF` | Returns `{ base, quote, rate, date }` |

### Not yet implemented

`SnapshotService` (all methods), `ExcelExporter`, `PdfExporter`, `Program.cs` (DI wiring).
