using CryptoSnap.Interfaces;
using CryptoSnap.Models;
using Microsoft.Extensions.Options;

namespace CryptoSnap.Services;

public class PortfolioService : IPortfolioService
{
    // Maps ticker symbol (config key) → CoinGecko coin ID (API parameter)
    private static readonly Dictionary<string, string> SymbolToId = new(StringComparer.OrdinalIgnoreCase)
    {
        ["BTC"] = "bitcoin",
        ["ETH"] = "ethereum",
        ["SOL"] = "solana",
    };

    private readonly ICoinGeckoService _coinGeckoService;
    private readonly IExchangeRateService _exchangeRateService;
    private readonly Dictionary<string, decimal> _holdings;

    public PortfolioService(
        ICoinGeckoService coinGeckoService,
        IExchangeRateService exchangeRateService,
        IOptions<Dictionary<string, decimal>> holdingsOptions)
    {
        _coinGeckoService = coinGeckoService;
        _exchangeRateService = exchangeRateService;
        _holdings = holdingsOptions.Value;
    }

    public async Task<IReadOnlyList<PortfolioEntry>> BuildPortfolioAsync(CancellationToken cancellationToken = default)
    {
        var coinGeckoIds = _holdings.Keys
            .Where(SymbolToId.ContainsKey)
            .Select(s => SymbolToId[s]);

        var pricesTask = _coinGeckoService.GetPricesAsync(coinGeckoIds, cancellationToken);
        var rateTask   = _exchangeRateService.GetUsdToHufRateAsync(cancellationToken);

        await Task.WhenAll(pricesTask, rateTask);

        var prices  = pricesTask.Result.ToDictionary(p => p.Symbol, StringComparer.OrdinalIgnoreCase);
        var usdToHuf = rateTask.Result.Rate;

        var entries = new List<PortfolioEntry>();

        foreach (var (symbol, amount) in _holdings)
        {
            if (!prices.TryGetValue(symbol, out var coinPrice))
                continue;

            var valueUsd = coinPrice.PriceUsd * amount;

            entries.Add(new PortfolioEntry
            {
                Symbol   = coinPrice.Symbol,
                Amount   = amount,
                PriceUsd = coinPrice.PriceUsd,
                PriceHuf = coinPrice.PriceUsd * usdToHuf,
                ValueUsd = valueUsd,
                ValueHuf = valueUsd * usdToHuf,
            });
        }

        return entries;
    }
}
