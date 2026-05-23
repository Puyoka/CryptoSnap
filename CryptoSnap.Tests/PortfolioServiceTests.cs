using CryptoSnap.Interfaces;
using CryptoSnap.Models;
using CryptoSnap.Services;
using Microsoft.Extensions.Options;
using Moq;

namespace CryptoSnap.Tests;

public class PortfolioServiceTests
{
    private const string BtcId   = "bitcoin";
    private const decimal BtcPrice = 100_000m;
    private const decimal UsdHuf  = 300m;
    private const decimal BtcAmount = 0.5m;

    private static PortfolioService BuildService(
        IEnumerable<CoinPrice> prices,
        ExchangeRate rate)
    {
        var coinGecko = new Mock<ICoinGeckoService>();
        coinGecko
            .Setup(s => s.GetPricesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(prices.ToList().AsReadOnly());

        var exchangeRate = new Mock<IExchangeRateService>();
        exchangeRate
            .Setup(s => s.GetUsdToHufRateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(rate);

        var holdings = new Dictionary<string, decimal> { ["BTC"] = BtcAmount };
        var options  = Options.Create(holdings);

        return new PortfolioService(coinGecko.Object, exchangeRate.Object, options);
    }

    private static (IEnumerable<CoinPrice> prices, ExchangeRate rate) DefaultMocks() =>
    (
        [new CoinPrice { Symbol = "BTC", Name = "Bitcoin", PriceUsd = BtcPrice, FetchedAt = DateTime.UtcNow }],
        new ExchangeRate { BaseCurrency = "USD", TargetCurrency = "HUF", Rate = UsdHuf, FetchedAt = DateTime.UtcNow }
    );

    [Fact]
    public async Task TestBuildPortfolio_CalculatesUsdValueCorrectly()
    {
        var (prices, rate) = DefaultMocks();
        var service = BuildService(prices, rate);

        var result = await service.BuildPortfolioAsync();

        var btc = Assert.Single(result);
        Assert.Equal(BtcPrice * BtcAmount, btc.ValueUsd); // 0.5 * 100_000 = 50_000
    }

    [Fact]
    public async Task TestBuildPortfolio_CalculatesHufValueCorrectly()
    {
        var (prices, rate) = DefaultMocks();
        var service = BuildService(prices, rate);

        var result = await service.BuildPortfolioAsync();

        var btc = Assert.Single(result);
        Assert.Equal(BtcPrice * BtcAmount * UsdHuf, btc.ValueHuf); // 50_000 * 300 = 15_000_000
    }

    [Fact]
    public async Task TestBuildPortfolio_WhenCoinGeckoFails_ThrowsException()
    {
        var coinGecko = new Mock<ICoinGeckoService>();
        coinGecko
            .Setup(s => s.GetPricesAsync(It.IsAny<IEnumerable<string>>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("CoinGecko API hiba: 429 Too Many Requests"));

        var exchangeRate = new Mock<IExchangeRateService>();
        exchangeRate
            .Setup(s => s.GetUsdToHufRateAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ExchangeRate { Rate = UsdHuf });

        var options = Options.Create(new Dictionary<string, decimal> { ["BTC"] = BtcAmount });
        var service = new PortfolioService(coinGecko.Object, exchangeRate.Object, options);

        await Assert.ThrowsAsync<HttpRequestException>(() => service.BuildPortfolioAsync());
    }
}
