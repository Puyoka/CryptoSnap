using System.Globalization;
using System.Text;
using CryptoSnap.Interfaces;
using CryptoSnap.Models;

namespace CryptoSnap.Services;

public class DailyReportService : IDailyReportService
{
    private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

    public string GenerateReport(
        IReadOnlyList<PortfolioEntry> entries,
        ExchangeRate rate,
        IReadOnlyDictionary<string, decimal>? previousPrices = null)
    {
        bool hasPrev = previousPrices is { Count: > 0 };
        var sb = new StringBuilder();

        sb.AppendLine(new string('═', 63));
        sb.AppendLine($"📅 {DateTime.UtcNow.ToString("yyyy-MM-dd HH:mm", Inv)} | USD/HUF: {rate.Rate.ToString("F2", Inv)}");
        sb.AppendLine(new string('═', 63));

        if (hasPrev)
            sb.AppendLine("Coin │ Mennyiség  │   USD Ár │   Δ1d │  USD Érték │   HUF Érték");
        else
            sb.AppendLine("Coin │ Mennyiség  │   USD Ár │  USD Érték │   HUF Érték");

        sb.AppendLine(hasPrev
            ? "─────┼────────────┼──────────┼───────┼────────────┼────────────"
            : "─────┼────────────┼──────────┼────────────┼────────────");

        decimal prevTotalUsd = 0m;
        bool    anyPrevKnown = false;

        foreach (var e in entries)
        {
            string delta = "—";

            if (hasPrev && previousPrices!.TryGetValue(e.Symbol, out var prevPrice) && prevPrice != 0)
            {
                var pct = (e.PriceUsd - prevPrice) / prevPrice * 100m;
                delta        = (pct >= 0 ? "+" : "") + pct.ToString("F1", Inv) + "%";
                prevTotalUsd += prevPrice * e.Amount;
                anyPrevKnown =  true;
            }
            else if (hasPrev)
            {
                prevTotalUsd += e.ValueUsd;
            }

            if (hasPrev)
                sb.AppendLine(string.Format(Inv,
                    "{0,-4} │ {1,10:F4} │ {2,8:N0}  │ {3,7} │ {4,10:N2} │ {5,11:N0}",
                    e.Symbol, e.Amount, e.PriceUsd, delta, e.ValueUsd, e.ValueHuf));
            else
                sb.AppendLine(string.Format(Inv,
                    "{0,-4} │ {1,10:F4} │ {2,8:N0}  │ {3,10:N2} │ {4,11:N0}",
                    e.Symbol, e.Amount, e.PriceUsd, e.ValueUsd, e.ValueHuf));
        }

        sb.AppendLine(hasPrev
            ? "─────┴────────────┴──────────┴───────┴────────────┴────────────"
            : "─────┴────────────┴──────────┴────────────┴────────────");

        var totalUsd = entries.Sum(e => e.ValueUsd);
        var totalHuf = entries.Sum(e => e.ValueHuf);

        sb.AppendLine(string.Format(Inv, "TOTAL{0}{1:N2}   {2:N0}",
            hasPrev ? new string(' ', 34) : new string(' ', 23),
            totalUsd, totalHuf));

        if (hasPrev && anyPrevKnown && prevTotalUsd != 0)
        {
            var diff = totalUsd - prevTotalUsd;
            var pct  = diff / prevTotalUsd * 100m;
            var sign = diff >= 0 ? "+" : "-";
            sb.AppendLine(string.Format(Inv,
                "Változás előző naphoz: {0}${1:N2} ({0}{2:F1}%)", sign, Math.Abs(diff), Math.Abs(pct)));
        }

        sb.AppendLine();
        return sb.ToString();
    }
}
