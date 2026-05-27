using System.Globalization;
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
        var sut    = new DailyReportService();
        var result = sut.GenerateReport(DefaultEntries(), DefaultRate);

        Assert.Contains("USD/HUF: 387.25",                         result);
        Assert.Contains(DateTime.UtcNow.ToString("yyyy-MM-dd"), result);
    }

    [Fact]
    public void GenerateReport_FormatsHufWithThousandSeparator()
    {
        var sut    = new DailyReportService();
        var result = sut.GenerateReport(DefaultEntries(), DefaultRate);

        // 47_100 * 387.25 = 18_238_575 → "18,238,575"
        Assert.Matches(@"\d{1,3}(,\d{3})+", result);
    }
}
