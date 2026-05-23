using System.Globalization;
using System.Net;
using System.Text;
using CryptoSnap.Services;
using Moq;
using Moq.Protected;

namespace CryptoSnap.Tests;

public class ExchangeRateServiceTests
{
    [Fact]
    public async Task TestGetUsdToHufRate_ReturnsParsedRate()
    {
        const decimal expectedRate = 309.63m;

        var rateStr = expectedRate.ToString(CultureInfo.InvariantCulture);
        var json = $$$"""{"date":"2026-05-23","base":"USD","quote":"HUF","rate":{{{rateStr}}}}""";

        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.OK,
                Content    = new StringContent(json, Encoding.UTF8, "application/json"),
            });

        var httpClient = new HttpClient(handlerMock.Object)
        {
            BaseAddress = new Uri("https://api.frankfurter.dev/")
        };

        var factoryMock = new Mock<IHttpClientFactory>();
        factoryMock
            .Setup(f => f.CreateClient("Frankfurter"))
            .Returns(httpClient);

        var service = new ExchangeRateService(factoryMock.Object);

        var result = await service.GetUsdToHufRateAsync();

        Assert.Equal("USD", result.BaseCurrency);
        Assert.Equal("HUF", result.TargetCurrency);
        Assert.Equal(expectedRate, result.Rate);
    }

    [Fact]
    public async Task TestGetUsdToHufRate_WhenApiFails_ThrowsHttpRequestException()
    {
        var handlerMock = new Mock<HttpMessageHandler>();
        handlerMock
            .Protected()
            .Setup<Task<HttpResponseMessage>>(
                "SendAsync",
                ItExpr.IsAny<HttpRequestMessage>(),
                ItExpr.IsAny<CancellationToken>())
            .ReturnsAsync(new HttpResponseMessage
            {
                StatusCode = HttpStatusCode.ServiceUnavailable,
            });

        var httpClient = new HttpClient(handlerMock.Object)
        {
            BaseAddress = new Uri("https://api.frankfurter.dev/")
        };

        var factoryMock = new Mock<IHttpClientFactory>();
        factoryMock
            .Setup(f => f.CreateClient("Frankfurter"))
            .Returns(httpClient);

        var service = new ExchangeRateService(factoryMock.Object);

        await Assert.ThrowsAsync<HttpRequestException>(() => service.GetUsdToHufRateAsync());
    }
}
