using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization;
using CryptoSnap.Interfaces;
using CryptoSnap.Models;
using Polly;
using Polly.Retry;

namespace CryptoSnap.Services;

public class CoinGeckoService : ICoinGeckoService
{
    private const string BaseUrl = "api/v3/simple/price";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    // CoinGecko ID → (Symbol, Name)
    private static readonly Dictionary<string, (string Symbol, string Name)> KnownCoins = new()
    {
        ["bitcoin"]  = ("BTC", "Bitcoin"),
        ["ethereum"] = ("ETH", "Ethereum"),
        ["solana"]   = ("SOL", "Solana"),
    };

    private static readonly ResiliencePipeline<HttpResponseMessage> RetryPipeline =
        new ResiliencePipelineBuilder<HttpResponseMessage>()
            .AddRetry(new RetryStrategyOptions<HttpResponseMessage>
            {
                ShouldHandle = new PredicateBuilder<HttpResponseMessage>()
                    .HandleResult(r => r.StatusCode == HttpStatusCode.TooManyRequests),
                MaxRetryAttempts = 4,
                BackoffType = DelayBackoffType.Exponential,
                Delay = TimeSpan.FromSeconds(2),
                UseJitter = true,
            })
            .Build();

    private readonly IHttpClientFactory _httpClientFactory;

    public CoinGeckoService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<IReadOnlyList<CoinPrice>> GetPricesAsync(
        IEnumerable<string> coinIds,
        CancellationToken cancellationToken = default)
    {
        var ids = string.Join(',', coinIds);
        var requestUri = $"{BaseUrl}?ids={ids}&vs_currencies=usd";

        using var client = _httpClientFactory.CreateClient("CoinGecko");

        using var response = await RetryPipeline.ExecuteAsync(
            async ct => await client.GetAsync(requestUri, ct),
            cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"CoinGecko API hiba: {(int)response.StatusCode} {response.ReasonPhrase} — {requestUri}");
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var raw = JsonSerializer.Deserialize<Dictionary<string, CoinPriceDto>>(body, JsonOptions)
            ?? throw new InvalidOperationException("CoinGecko API üres vagy érvénytelen JSON választ adott vissza.");

        var fetchedAt = DateTime.UtcNow;

        return raw.Select(kvp =>
        {
            var (symbol, name) = KnownCoins.TryGetValue(kvp.Key, out var meta)
                ? meta
                : (kvp.Key.ToUpperInvariant(), kvp.Key);

            return new CoinPrice
            {
                Symbol    = symbol,
                Name      = name,
                PriceUsd  = kvp.Value.Usd,
                FetchedAt = fetchedAt,
            };
        }).ToList();
    }

    private sealed record CoinPriceDto([property: JsonPropertyName("usd")] decimal Usd);
}
