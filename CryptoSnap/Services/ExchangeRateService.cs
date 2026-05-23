using System.Text.Json;
using System.Text.Json.Serialization;
using CryptoSnap.Interfaces;
using CryptoSnap.Models;

namespace CryptoSnap.Services;

public class ExchangeRateService : IExchangeRateService
{
    private const string RequestUri = "v2/rate/USD/HUF";

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly IHttpClientFactory _httpClientFactory;

    public ExchangeRateService(IHttpClientFactory httpClientFactory)
    {
        _httpClientFactory = httpClientFactory;
    }

    public async Task<ExchangeRate> GetUsdToHufRateAsync(CancellationToken cancellationToken = default)
    {
        using var client = _httpClientFactory.CreateClient("Frankfurter");
        using var response = await client.GetAsync(RequestUri, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"Frankfurter API hiba: {(int)response.StatusCode} {response.ReasonPhrase} — {RequestUri}");
        }

        var body = await response.Content.ReadAsStringAsync(cancellationToken);
        var dto = JsonSerializer.Deserialize<FrankfurterRateResponse>(body, JsonOptions)
            ?? throw new InvalidOperationException("Frankfurter API üres vagy érvénytelen JSON választ adott vissza.");

        return new ExchangeRate
        {
            BaseCurrency = dto.Base,
            TargetCurrency = dto.Quote,
            Rate = dto.Rate,
            FetchedAt = DateTime.UtcNow
        };
    }

    private sealed record FrankfurterRateResponse(
        string Base,
        string Quote,
        decimal Rate,
        [property: JsonPropertyName("date")] DateOnly Date);
}
