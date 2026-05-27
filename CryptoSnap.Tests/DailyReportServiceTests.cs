using CryptoSnap.Models;
using CryptoSnap.Services;

namespace CryptoSnap.Tests;

public class DailyReportServiceTests
{
    private static readonly ExchangeRate DefaultRate = new()
    {
        BaseCurrency   = "USD",
        TargetCurrency = "HUF",
        Rate           = 387.25m,
        FetchedAt      = DateTime.UtcNow,
    };

    // BTC: 0.5 db, ár: 94_200 USD → értéke 47_100 USD / 18_238_575 HUF
    // ETH: 5.0 db, ár:  3_420 USD → értéke 17_100 USD /  6_624_975 HUF
    private static IReadOnlyList<PortfolioEntry> DefaultEntries() =>
    [
        new PortfolioEntry
        {
            Symbol   = "BTC",
            Amount   = 0.5m,
            PriceUsd = 94_200m,
            PriceHuf = 94_200m * 387.25m,
            ValueUsd = 47_100m,
            ValueHuf = 47_100m * 387.25m,
        },
        new PortfolioEntry
        {
            Symbol   = "ETH",
            Amount   = 5m,
            PriceUsd = 3_420m,
            PriceHuf = 3_420m * 387.25m,
            ValueUsd = 17_100m,
            ValueHuf = 17_100m * 387.25m,
        },
    ];

    // ── Phase 1: NoPrevious ────────────────────────────────────────────────────

    [Fact]
    public void GenerateReport_WithNoPrevious_OmitsDeltaColumn()
    {
        var sut    = new DailyReportService();
        var result = sut.GenerateReport(DefaultEntries(), DefaultRate);

        Assert.DoesNotContain("Δ1d", result);
        Assert.DoesNotContain("Változás előző naphoz", result);
    }

    [Fact]
    public void GenerateReport_WithNoPrevious_ContainsSymbolsAndTotal()
    {
        var sut    = new DailyReportService();
        var result = sut.GenerateReport(DefaultEntries(), DefaultRate);

        Assert.Contains("BTC",   result);
        Assert.Contains("ETH",   result);
        Assert.Contains("TOTAL", result);
    }

    [Fact]
    public void GenerateReport_HeaderContainsDateAndUsdHuf()
    {
        var sut      = new DailyReportService();
        var before   = DateTime.UtcNow.ToString("yyyy-MM-dd");
        var result   = sut.GenerateReport(DefaultEntries(), DefaultRate);

        Assert.Contains("USD/HUF: 387.25", result);
        Assert.Contains(before, result);
    }

    [Fact]
    public void GenerateReport_FormatsHufWithThousandSeparator()
    {
        var sut    = new DailyReportService();
        var result = sut.GenerateReport(DefaultEntries(), DefaultRate);

        // 47_100 * 387.25 = 18_238_575 → "18,238,575"
        Assert.Matches(@"\d{1,3}(,\d{3})+", result);
    }

    // ── Phase 2: WithPrevious ──────────────────────────────────────────────────

    [Fact]
    public void GenerateReport_WithPrevious_ComputesPositiveDelta()
    {
        var sut = new DailyReportService();
        // BTC prev: 90_000 → most: 94_200
        // (94200 - 90000) / 90000 * 100 = 4.666...% → "+4.7%"
        var prev = new Dictionary<string, decimal> { ["BTC"] = 90_000m, ["ETH"] = 3_420m };

        var result = sut.GenerateReport(DefaultEntries(), DefaultRate, prev);

        Assert.Contains("+4.7%", result);
    }

    [Fact]
    public void GenerateReport_WithPrevious_ComputesNegativeDelta()
    {
        var sut = new DailyReportService();
        // ETH prev: 3_527 → most: 3_420
        // (3420 - 3527) / 3527 * 100 = -3.033...% → "-3.0%"
        var prev = new Dictionary<string, decimal> { ["BTC"] = 94_200m, ["ETH"] = 3_527m };

        var result = sut.GenerateReport(DefaultEntries(), DefaultRate, prev);

        Assert.Contains("-3.0%", result);
    }

    [Fact]
    public void GenerateReport_WithPrevious_ShowsTotalPortfolioChange()
    {
        var sut = new DailyReportService();
        // prev total: 0.5 * 90_000 + 5 * 3_420 = 45_000 + 17_100 = 62_100 USD
        // now total:  47_100 + 17_100 = 64_200 USD
        // delta: +2_100 USD
        var prev = new Dictionary<string, decimal> { ["BTC"] = 90_000m, ["ETH"] = 3_420m };

        var result = sut.GenerateReport(DefaultEntries(), DefaultRate, prev);

        Assert.Contains("Változás előző naphoz", result);
        Assert.Contains("+$2,100.00", result);
    }

    // ── Phase 3: Edge cases ────────────────────────────────────────────────────

    [Fact]
    public void GenerateReport_MissingSymbolInPrevious_ShowsDash()
    {
        var sut = new DailyReportService();
        // ETH nincs a previous dict-ben → Δ1d = "—"
        var prev = new Dictionary<string, decimal> { ["BTC"] = 94_200m };

        var result = sut.GenerateReport(DefaultEntries(), DefaultRate, prev);

        var lines = result.Split('\n');
        Assert.Contains(lines, l => l.Contains("ETH") && l.Contains("—"));
        Assert.DoesNotContain(lines, l => l.Contains("BTC") && l.Contains("—"));
    }
}
