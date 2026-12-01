using Moq;
using SplitwiseClone.Application.DTOs.Currencies;
using SplitwiseClone.Application.Interfaces;
using SplitwiseClone.Application.Interfaces.Repositories;
using SplitwiseClone.Application.Services;
using SplitwiseClone.Domain.Entities;
using Xunit;

namespace SplitwiseClone.Application.Tests;

public sealed class CurrencyServiceTests
{
    [Fact]
    public async Task ConvertAsync_ConvertsUsingRatesFromCurrencyCatalog()
    {
        var currencies = new Mock<ICurrencyRepository>();
        currencies.Setup(repository => repository.GetByCodeAsync(It.IsAny<string>(), default))
            .ReturnsAsync((string code, CancellationToken _) => new Currency { Code = code, Name = code });
        var rates = new Mock<IExchangeRateProvider>();
        rates.Setup(provider => provider.GetHryvniaRateAsync("EUR", It.IsAny<DateOnly>(), default)).ReturnsAsync(49.4942m);
        rates.Setup(provider => provider.GetHryvniaRateAsync("UAH", It.IsAny<DateOnly>(), default)).ReturnsAsync(1m);
        var service = new CurrencyService(currencies.Object, rates.Object);

        var result = await service.ConvertAsync(new ConvertCurrencyDto("eur", 100m, "uah"));

        Assert.Equal(49.4942m, result.ExchangeRate);
        Assert.Equal(4949.42m, result.ConvertedAmount);
        Assert.Equal("EUR", result.OriginalCurrency);
        Assert.Equal("UAH", result.ConvertedCurrency);
    }
}
