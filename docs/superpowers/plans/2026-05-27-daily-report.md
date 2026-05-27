# Daily Report Feature Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Napi automatikus portfolio riport: `daily-report` CLI parancs + CCR routine, ami minden reggel 7:00-kor (Budapest) futtatja az appot és hozzáfűzi az eredményt egy Google Drive dokumentumhoz.

**Architecture:** Az új `IDailyReportService` / `DailyReportService` pure függvény — I/O mentes, triviálisan unit-tesztelhető. A `daily-report` CLI command a meglévő `IPortfolioService` + `IExchangeRateService` service-eket hívja párhuzamosan, majd a formatter adja a stdout outputot. A CCR routine olvassa a Drive doc előző bejegyzéséből az árakat, átadja `--previous` JSON-ként az appnak, és hozzáfűzi az outputot a doc-hoz.

**Tech Stack:** .NET 10, xUnit, `System.CommandLine` 2.0.8, `CultureInfo.InvariantCulture` a szám-formázáshoz, CCR + Google Drive MCP

---

## Érintett fájlok

| Fájl | Változás |
|---|---|
| `CryptoSnap/Interfaces/IDailyReportService.cs` | Létrehozás |
| `CryptoSnap/Services/DailyReportService.cs` | Létrehozás |
| `CryptoSnap/Program.cs` | Módosítás: DI + `daily-report` command |
| `CryptoSnap.Tests/DailyReportServiceTests.cs` | Létrehozás |

---

## Task 1: IDailyReportService interface + DailyReportService skeleton

**Files:**
- Create: `CryptoSnap/Interfaces/IDailyReportService.cs`
- Create: `CryptoSnap/Services/DailyReportService.cs`

- [ ] **Step 1: Hozd létre az interface-t**

```csharp
// CryptoSnap/Interfaces/IDailyReportService.cs
using CryptoSnap.Models;

namespace CryptoSnap.Interfaces;

public interface IDailyReportService
{
    string GenerateReport(
        IReadOnlyList<PortfolioEntry> entries,
        ExchangeRate rate,
        IReadOnlyDictionary<string, decimal>? previousPrices = null);
}
```

- [ ] **Step 2: Hozd létre a skeleton implementációt**

```csharp
// CryptoSnap/Services/DailyReportService.cs
using CryptoSnap.Interfaces;
using CryptoSnap.Models;

namespace CryptoSnap.Services;

public class DailyReportService : IDailyReportService
{
    public string GenerateReport(
        IReadOnlyList<PortfolioEntry> entries,
        ExchangeRate rate,
        IReadOnlyDictionary<string, decimal>? previousPrices = null)
        => throw new NotImplementedException();
}
```

- [ ] **Step 3: Ellenőrizd, hogy a meglévő tesztek még mindig zölden futnak**

```
dotnet test
```

Elvárt: `3 passed, 0 failed` (a meglévő PortfolioServiceTests + ExchangeRateServiceTests)

- [ ] **Step 4: Commit**

```
git add CryptoSnap/Interfaces/IDailyReportService.cs CryptoSnap/Services/DailyReportService.cs
git commit -m "feat: add IDailyReportService interface and skeleton"
```

---

## Task 2: TDD Phase 1 — NoPrevious tesztek + alap formázás

**Files:**
- Create: `CryptoSnap.Tests/DailyReportServiceTests.cs`
- Modify: `CryptoSnap/Services/DailyReportService.cs`

- [ ] **Step 1: Hozd létre a tesztfájlt a 4 Phase-1 teszttel**

```csharp
// CryptoSnap.Tests/DailyReportServiceTests.cs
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
```

- [ ] **Step 2: Futtasd a teszteket — mind a 4-nek FAIL-elnie kell (NotImplementedException)**

```
dotnet test --filter "FullyQualifiedName~DailyReportServiceTests"
```

Elvárt: `4 failed` — NotImplementedException

- [ ] **Step 3: Implementáld az alap formázást (delta nélkül)**

```csharp
// CryptoSnap/Services/DailyReportService.cs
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
                    "{0,-4} │ {1,10:F4} │ {2,8:N0}  │ {3,5} │ {4,10:N2} │ {5,11:N0}",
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
            var sign = diff >= 0 ? "+" : "";
            sb.AppendLine(string.Format(Inv,
                "Változás előző naphoz: {0}${1:N2} ({0}{2:F1}%)", sign, diff, pct));
        }

        sb.AppendLine();
        return sb.ToString();
    }
}
```

- [ ] **Step 4: Futtasd a Phase-1 teszteket — mind a 4-nek PASS-olnia kell**

```
dotnet test --filter "FullyQualifiedName~DailyReportServiceTests"
```

Elvárt: `4 passed, 0 failed`

- [ ] **Step 5: Futtasd az összes tesztet — nincs regresszió**

```
dotnet test
```

Elvárt: `7 passed, 0 failed`

- [ ] **Step 6: Commit**

```
git add CryptoSnap.Tests/DailyReportServiceTests.cs CryptoSnap/Services/DailyReportService.cs
git commit -m "feat: implement DailyReportService base formatting (TDD phase 1)"
```

---

## Task 3: TDD Phase 2 — WithPrevious delta tesztek

**Files:**
- Modify: `CryptoSnap.Tests/DailyReportServiceTests.cs` (3 teszt hozzáadása)

- [ ] **Step 1: Add a 3 WithPrevious tesztet a DailyReportServiceTests osztályhoz**

A meglévő `GenerateReport_FormatsHufWithThousandSeparator` teszt **után** szúrd be:

```csharp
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
        // ETH prev: 3_527.64 → most: 3_420
        // (3420 - 3527.64) / 3527.64 * 100 = -3.049...% → "-3.0%"
        var prev = new Dictionary<string, decimal> { ["BTC"] = 94_200m, ["ETH"] = 3_527.64m };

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
        Assert.Contains("+$2,100", result);
    }
```

- [ ] **Step 2: Futtasd a 3 új tesztet — PASS-olniuk kell (az implementáció már kész)**

```
dotnet test --filter "FullyQualifiedName~DailyReportServiceTests"
```

Elvárt: `7 passed, 0 failed`

> Ha valamelyik FAIL: ellenőrizd a % számítást és a `string.Format` sign-kezelését a `DailyReportService`-ben.

- [ ] **Step 3: Commit**

```
git add CryptoSnap.Tests/DailyReportServiceTests.cs
git commit -m "test: add WithPrevious delta tests (TDD phase 2)"
```

---

## Task 4: TDD Phase 3 — Edge case tesztek

**Files:**
- Modify: `CryptoSnap.Tests/DailyReportServiceTests.cs` (1 teszt hozzáadása)

- [ ] **Step 1: Add a MissingSymbol edge case tesztet**

A `ShowsTotalPortfolioChange` teszt **után** szúrd be:

```csharp
    // ── Phase 3: Edge cases ────────────────────────────────────────────────────

    [Fact]
    public void GenerateReport_MissingSymbolInPrevious_ShowsDash()
    {
        var sut = new DailyReportService();
        // ETH nincs a previous dict-ben → Δ1d = "—"
        var prev = new Dictionary<string, decimal> { ["BTC"] = 94_200m };

        var result = sut.GenerateReport(DefaultEntries(), DefaultRate, prev);

        Assert.Contains("—", result);
    }
```

- [ ] **Step 2: Futtasd az összes tesztet**

```
dotnet test
```

Elvárt: `8 passed, 0 failed`

- [ ] **Step 3: Commit**

```
git add CryptoSnap.Tests/DailyReportServiceTests.cs
git commit -m "test: add MissingSymbol edge case test (TDD phase 3)"
```

---

## Task 5: daily-report CLI command + DI regisztráció

**Files:**
- Modify: `CryptoSnap/Program.cs`

- [ ] **Step 1: Add DI regisztrációt a `services.AddTransient<PdfExporter>()` sor után**

A `services.AddTransient<PdfExporter>();` sor **után** szúrd be:

```csharp
services.AddScoped<IDailyReportService, DailyReportService>();
```

- [ ] **Step 2: Add a `daily-report` command-ot a `root.Add(exportCmd)` sor után**

A `root.Add(exportCmd);` sor **után** szúrd be:

```csharp
// daily-report ─────────────────────────────────────────────────────────────────

var previousOpt = new Option<string?>("--previous")
{
    Description = "JSON az előző napi USD árakkal: '{\"BTC\":94000,\"ETH\":3420}'",
    Required    = false,
};

var dailyReportCmd = new Command("daily-report", "Napi portfolio riport stdout-ra (CCR routine használja)");
dailyReportCmd.Add(previousOpt);

dailyReportCmd.SetAction(async (parseResult, ct) =>
{
    var previousJson = parseResult.GetValue(previousOpt);

    IReadOnlyDictionary<string, decimal>? previousPrices = null;
    if (previousJson is not null)
    {
        previousPrices = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, decimal>>(previousJson)
            ?? throw new InvalidOperationException("Érvénytelen --previous JSON.");
    }

    await using var scope = provider.CreateAsyncScope();
    var sp = scope.ServiceProvider;

    var portfolio = sp.GetRequiredService<IPortfolioService>();
    var rates     = sp.GetRequiredService<IExchangeRateService>();
    var reporter  = sp.GetRequiredService<IDailyReportService>();

    var entriesTask = portfolio.BuildPortfolioAsync(ct);
    var rateTask    = rates.GetUsdToHufRateAsync(ct);
    await Task.WhenAll(entriesTask, rateTask);

    var report = reporter.GenerateReport(entriesTask.Result, rateTask.Result, previousPrices);
    Console.Write(report);
});

root.Add(dailyReportCmd);
```

- [ ] **Step 3: Build ellenőrzés**

```
dotnet build
```

Elvárt: `Build succeeded`

- [ ] **Step 4: Kézi smoke-test — futtasd az új parancsot**

```
dotnet run --project CryptoSnap/CryptoSnap.csproj -- daily-report
```

Elvárt: megjelenik a formázott táblázat `Δ1d` oszlop **nélkül**

- [ ] **Step 5: Kézi smoke-test — futtasd `--previous` argumentummal**

```
dotnet run --project CryptoSnap/CryptoSnap.csproj -- daily-report --previous "{\"BTC\":90000}"
```

Elvárt: megjelenik a táblázat `Δ1d` oszloppal, BTC-nél pozitív százalék, a többi coinnál `—`

- [ ] **Step 6: Futtasd az összes tesztet — nincs regresszió**

```
dotnet test
```

Elvárt: `8 passed, 0 failed`

- [ ] **Step 7: Commit**

```
git add CryptoSnap/Program.cs
git commit -m "feat: add daily-report CLI command with --previous option"
```

---

## Task 6: CCR Routine létrehozása

**Előfeltétel:** Hozz létre egy Google Docs dokumentumot "CryptoSnap Daily Log" névvel a Drive-on. Az első futáskor a `--previous` argumentum el fog maradni (nincs korábbi adat).

- [ ] **Step 1: Indítsd el a /schedule skill-t és válaszd a "Create" opciót**

```
/schedule
```

Válaszd: **Create**

- [ ] **Step 2: Konfiguráld a rutint az alábbiak szerint**

**Név:** `CryptoSnap Daily Report`  
**Ütemezés:** `0 5 * * *` (UTC = 07:00 Budapest nyáron; télen `0 6 * * *`-ra módosítsd)  
**Model:** `claude-sonnet-4-6`  
**Environment:** Full (`env_01XXZQYbF3E8tc5GcQ8yPgEx`)  
**MCP:** Google Drive  
**Repo:** `https://github.com/Puyoka/CryptoSnap`

**Prompt (szó szerint add meg):**

```
CryptoSnap napi riport futtatása és Google Drive-ba mentése.

LÉPÉSEK:

1. Build:
   cd /repo && dotnet build

2. Olvasd be a "CryptoSnap Daily Log" nevű Google Drive dokumentumot.
   Ha nem létezik, hozd létre üres dokumentumként.

3. Az utolsó bejegyzésből nyerd ki az előző napi USD árakat.
   Keress ilyen mintájú sorokat (3. pipe-szeparált oszlop = USD Ár):
     BTC  │     0.5000 │  94,200  │ ...
   Az árból távolítsd el a vesszőket, majd parse-old decimal-ként.
   Buildj egy JSON-t: {"BTC": 94200, "ETH": 3420, "SOL": 180}
   Ha nincs korábbi bejegyzés (első futás), hagyd ki a --previous argumentumot.

4. Futtasd az appot:
   Ha van previous: dotnet run --project CryptoSnap/CryptoSnap.csproj -- daily-report --previous '{"BTC":94200,...}'
   Ha nincs:        dotnet run --project CryptoSnap/CryptoSnap.csproj -- daily-report
   Mentsd el a stdout outputot.

5. Fűzd hozzá a stdout outputot a Google Drive dokumentum végéhez.

6. Jelezd sikeresen: "✅ CryptoSnap daily report appended."
```

- [ ] **Step 3: Ellenőrizd, hogy a rutin megjelent**

```
/schedule → List
```

Elvárt: megjelenik a "CryptoSnap Daily Report" rutin, következő futás ~07:00 Budapest

- [ ] **Step 4: Tesztelj azonnal egy manuális futtatással**

```
/schedule → Run now → CryptoSnap Daily Report
```

Elvárt: a rutin lefut és a Google Drive "CryptoSnap Daily Log" doc-ban megjelenik az első bejegyzés
