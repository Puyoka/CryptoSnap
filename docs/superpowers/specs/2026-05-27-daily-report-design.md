# Daily Report Feature — Design Spec

**Dátum:** 2026-05-27  
**Feature:** CryptoSnap napi automatikus futtatása felhőben, Google Drive-ba mentéssel

---

## Cél

A CryptoSnap portfolio snapshot naponta, automatikusan, 07:00 Budapest időpontban fusson le
egy CCR (Claude Code Remote) routine keretében. Az eredmény — teljes coin táblázat +
előző naphoz képesti % változás — egy Google Drive szöveges dokumentumhoz kerüljön hozzáfűzésre.

---

## Architektúra

### Új C# komponensek

| Fájl | Felelősség |
|---|---|
| `Interfaces/IDailyReportService.cs` | Interface a report generáláshoz |
| `Services/DailyReportService.cs` | Pure formázó logika + % számítás |
| `Program.cs` (módosítás) | `daily-report` CLI command + `--previous` option |

### Adatfolyam

```
CCR agent
  │
  ├─ Google Drive MCP: olvassa a doc utolsó bejegyzését
  │     → kinyeri: {"BTC": 94000, "ETH": 3400, "SOL": 171}
  │
  ├─ dotnet run -- daily-report --previous '{"BTC":94000,...}'
  │     │
  │     ├─ PortfolioService.BuildPortfolioAsync()   ─┐ párhuzam
  │     └─ ExchangeRateService.GetUsdToHufRate()    ─┘ (Task.WhenAll)
  │           │
  │           └─ DailyReportService.GenerateReport(entries, rate, prevPrices)
  │                 → formázott szöveg → stdout
  │
  └─ Google Drive MCP: hozzáfűzi a stdout-ot a doc-hoz
```

---

## Interface

```csharp
public interface IDailyReportService
{
    string GenerateReport(
        IReadOnlyList<PortfolioEntry> entries,
        ExchangeRate rate,
        IReadOnlyDictionary<string, decimal>? previousPrices = null);
}
```

`GenerateReport` pure függvény: nincs I/O, nincs DB-hozzáférés. Bemenetek a domain
objektumok, kimenet `string`. Triviálisan unit-tesztelhető.

---

## CLI parancs

```
dotnet run -- daily-report [--previous <json>]
```

**`--previous` formátum:**
```json
{"BTC": 92000, "ETH": 3447, "SOL": 171.2}
```

Ha `--previous` hiányzik (pl. első futás): a Δ1d oszlop és az összesítő változás-sor elmarad.

---

## Output formátum

```
═══════════════════════════════════════════════════════════════
📅 2026-05-28 07:02 | USD/HUF: 387.25
═══════════════════════════════════════════════════════════════
Coin │ Mennyiség  │   USD Ár │   Δ1d │  USD Érték │   HUF Érték
─────┼────────────┼──────────┼───────┼────────────┼────────────
BTC  │     0.5000 │  94,200  │ +2.3% │  47,100.00 │ 18,231,075
ETH  │     5.0000 │   3,420  │ -0.8% │  17,100.00 │  6,616,770
SOL  │    50.0000 │     180  │ +5.1% │   9,000.00 │  3,483,000
─────┴────────────┴──────────┴───────┴────────────┴────────────
TOTAL                                   73,200.00   28,330,845
Változás előző naphoz: +$1,240.00 (+1.7%)

```

**Szabályok:**
- Ha egy coin nem szerepel `--previous`-ban: `Δ1d` = `—`
- Minden bejegyzés után egy üres sor (CCR könnyen megtalálja az utolsó bejegyzést)
- HUF értékek ezreselválasztóval

---

## Tesztelési stratégia

### Unit tesztek (`DailyReportServiceTests.cs`)

| Teszt | Mit ellenőriz |
|---|---|
| `GenerateReport_WithNoPrevious_OmitsDeltaColumn` | Δ1d oszlop és "Változás" sor hiányzik |
| `GenerateReport_WithPrevious_ComputesPositiveDelta` | +5% → `+5.0%` |
| `GenerateReport_WithPrevious_ComputesNegativeDelta` | -3.2% → `-3.2%` |
| `GenerateReport_WithPrevious_ShowsTotalPortfolioChange` | Összesített USD Δ és % helyes |
| `GenerateReport_MissingSymbolInPrevious_ShowsDash` | Ismeretlen coin → `—` |
| `GenerateReport_FormatsHufWithThousandSeparator` | HUF ezreselválasztó |
| `GenerateReport_HeaderContainsDate` | Fejléc tartalmazza a dátumot és USD/HUF-ot |

### TDD sorrend

1. `_WithNoPrevious_*` tesztek → kényszeríti ki az alap struktúrát
2. `_WithPrevious_*` tesztek → hozza be a % számítást
3. Edge case-ek (`MissingSymbol`, formázás)

---

## CCR Routine

- **Ütemezés:** `0 5 * * *` (UTC) = 07:00 Budapest nyáron (CEST, UTC+2). Télen (CET, UTC+1) ez 06:00 lenne — ha ez zavar, télen át kell írni `0 6 * * *`-ra.
- **Model:** claude-sonnet-4-6
- **MCP:** Gmail + Google Drive
- **Lépések:**
  1. `dotnet build`
  2. Google Drive MCP: doc utolsó bejegyzéséből `USD Ár` értékek kinyerése
  3. `dotnet run --project CryptoSnap/CryptoSnap.csproj -- daily-report [--previous '...']`
  4. Google Drive MCP: stdout hozzáfűzése a doc-hoz

---

## Nem része ennek a spec-nek

- SQLite snapshot mentés CCR-ből (külön feature)
- Email értesítés (külön feature)
- Excel/PDF export a CCR routine-ból (külön feature)
