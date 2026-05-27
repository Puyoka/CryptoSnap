using CryptoSnap.Data;
using CryptoSnap.Export;
using CryptoSnap.Interfaces;
using CryptoSnap.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using QuestPDF.Infrastructure;
using System.CommandLine;

QuestPDF.Settings.License = LicenseType.Community;

// ── Configuration ─────────────────────────────────────────────────────────────

var configuration = new ConfigurationBuilder()
    .SetBasePath(AppContext.BaseDirectory)
    .AddJsonFile("appsettings.json", optional: false, reloadOnChange: false)
    .Build();

// ── DI container ──────────────────────────────────────────────────────────────

var services = new ServiceCollection();

services.AddSingleton<IConfiguration>(configuration);

services.AddHttpClient("CoinGecko", client =>
{
    client.BaseAddress = new Uri("https://api.coingecko.com/");
    client.DefaultRequestHeaders.UserAgent.ParseAdd("CryptoSnap/1.0");
});

services.AddHttpClient("Frankfurter", client =>
    client.BaseAddress = new Uri("https://api.frankfurter.dev/"));

services.AddDbContext<AppDbContext>(options =>
    options.UseSqlite(configuration.GetConnectionString("DefaultConnection")));

services.AddScoped<ICoinGeckoService, CoinGeckoService>();
services.AddScoped<IExchangeRateService, ExchangeRateService>();
services.AddScoped<IPortfolioService, PortfolioService>();
services.AddScoped<ISnapshotService, SnapshotService>();

services.AddTransient<ExcelExporter>();
services.AddTransient<PdfExporter>();
services.AddScoped<IDailyReportService, DailyReportService>();

services.AddOptions();
services.Configure<Dictionary<string, decimal>>(configuration.GetSection("Portfolio"));

await using var provider = services.BuildServiceProvider();

// ── Startup: apply EF migrations ──────────────────────────────────────────────

await using (var startupScope = provider.CreateAsyncScope())
{
    var db = startupScope.ServiceProvider.GetRequiredService<AppDbContext>();
    await db.Database.MigrateAsync();
}

// ── CLI ───────────────────────────────────────────────────────────────────────

var root = new RootCommand("CryptoSnap – Crypto portfolio tracker");

// snapshot ─────────────────────────────────────────────────────────────────────

var snapshotCmd = new Command("snapshot", "Lekéri az árakat és elmenti snapshotként az adatbázisba");

snapshotCmd.SetAction(async (parseResult, ct) =>
{
    await using var scope = provider.CreateAsyncScope();
    var sp = scope.ServiceProvider;

    var portfolio = sp.GetRequiredService<IPortfolioService>();
    var rates     = sp.GetRequiredService<IExchangeRateService>();
    var snapshots = sp.GetRequiredService<ISnapshotService>();

    Console.WriteLine("Adatok lekérése...");

    var entriesTask = portfolio.BuildPortfolioAsync(ct);
    var rateTask    = rates.GetUsdToHufRateAsync(ct);
    await Task.WhenAll(entriesTask, rateTask);

    var snapshot = await snapshots.SaveSnapshotAsync(entriesTask.Result, rateTask.Result, ct);

    Console.WriteLine();
    Console.WriteLine($"Snapshot #{snapshot.Id} mentve — {snapshot.CreatedAt:yyyy-MM-dd HH:mm:ss} UTC");
    Console.WriteLine($"USD/HUF: {snapshot.UsdHufRate:F2}");
    Console.WriteLine();

    const string fmt = "{0,-5}  {1,11}  {2,13}  {3,13}  {4,13}  {5,16}";
    var sep = new string('─', 80);

    Console.WriteLine(fmt, "Coin", "Mennyiség", "USD Ár", "HUF Ár", "USD Érték", "HUF Érték");
    Console.WriteLine(sep);

    foreach (var e in snapshot.Entries)
        Console.WriteLine(fmt,
            e.Symbol,
            $"{e.Amount:F4}",
            $"{e.PriceUsd:N2}",
            $"{e.PriceHuf:N2}",
            $"{e.ValueUsd:N2}",
            $"{e.ValueHuf:N2}");

    Console.WriteLine(sep);
    Console.WriteLine(fmt, "TOTAL", "", "", "", $"{snapshot.TotalValueUsd:N2}", $"{snapshot.TotalValueHuf:N2}");
});

root.Add(snapshotCmd);

// list ─────────────────────────────────────────────────────────────────────────

var listCmd = new Command("list", "Listázza az összes mentett snapshotot");

listCmd.SetAction(async (parseResult, ct) =>
{
    await using var scope = provider.CreateAsyncScope();
    var snapshotService = scope.ServiceProvider.GetRequiredService<ISnapshotService>();

    var all = await snapshotService.GetSnapshotsAsync(ct);

    if (all.Count == 0)
    {
        Console.WriteLine("Nincs mentett snapshot. Futtasd először: dotnet run -- snapshot");
        return;
    }

    Console.WriteLine($"{"#",4}  {"Dátum (UTC)",-20}  {"USD/HUF",8}  {"Össz USD",14}  {"Össz HUF",16}  {"Coin",4}");
    Console.WriteLine(new string('─', 80));

    foreach (var s in all)
        Console.WriteLine($"{s.Id,4}  {s.CreatedAt:yyyy-MM-dd HH:mm:ss}  {s.UsdHufRate,8:F2}  {s.TotalValueUsd,14:N2}  {s.TotalValueHuf,16:N2}  {s.Entries.Count,4}");
});

root.Add(listCmd);

// export ───────────────────────────────────────────────────────────────────────

var formatOpt = new Option<string>("--format", new[] { "-f" })
{
    Description = "Export formátum: excel | pdf",
    Required = true,
};
formatOpt.AcceptOnlyFromAmong("excel", "pdf");

var outputOpt = new Option<string>("--output", new[] { "-o" })
{
    Description = "Kimeneti fájl neve (kiterjesztés nélkül)",
};
outputOpt.DefaultValueFactory = _ => "cryptosnap-export";

var exportCmd = new Command("export", "Exportálja a legfrissebb snapshotot");
exportCmd.Add(formatOpt);
exportCmd.Add(outputOpt);

exportCmd.SetAction(async (parseResult, ct) =>
{
    var format = parseResult.GetValue(formatOpt)!;
    var output = parseResult.GetValue(outputOpt) ?? "cryptosnap-export";

    await using var scope = provider.CreateAsyncScope();
    var sp = scope.ServiceProvider;

    var snapshotService = sp.GetRequiredService<ISnapshotService>();
    var snapshot = await snapshotService.GetLatestSnapshotAsync(ct);

    if (snapshot is null)
    {
        Console.Error.WriteLine("Nincs snapshot. Először futtasd: dotnet run -- snapshot");
        return;
    }

    if (format == "excel")
    {
        var path = EnsureExtension(output, ".xlsx");
        await sp.GetRequiredService<ExcelExporter>().ExportAsync(snapshot, path, ct);
        Console.WriteLine($"Excel exportálva: {Path.GetFullPath(path)}");
    }
    else
    {
        var path = EnsureExtension(output, ".pdf");
        await sp.GetRequiredService<PdfExporter>().ExportAsync(snapshot, path, ct);
        Console.WriteLine($"PDF exportálva: {Path.GetFullPath(path)}");
    }
});

root.Add(exportCmd);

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
        try
        {
            previousPrices = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, decimal>>(previousJson)
                ?? throw new InvalidOperationException("Érvénytelen --previous JSON.");
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or InvalidOperationException)
        {
            Console.Error.WriteLine($"Érvénytelen --previous JSON: {ex.Message}");
            Console.Error.WriteLine("Helyes formátum: '{\"BTC\":94000,\"ETH\":3420}'");
            return;
        }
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

return await root.Parse(args).InvokeAsync(null!, CancellationToken.None);

// ── Helpers ───────────────────────────────────────────────────────────────────

static string EnsureExtension(string path, string ext) =>
    path.EndsWith(ext, StringComparison.OrdinalIgnoreCase) ? path : path + ext;
