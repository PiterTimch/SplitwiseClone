using System.Net;
using System.Text;
using Microsoft.Extensions.Caching.Memory;
using SplitwiseClone.Application.Exceptions;
using SplitwiseClone.Infrastructure.Services;
using Xunit;

namespace SplitwiseClone.Application.Tests;

public sealed class NbuExchangeRateProviderTests
{
    [Fact]
    public async Task GetHryvniaRateAsync_ParsesAndCachesRate()
    {
        var handler = new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK)
        {
            Content = new StringContent("[{\"rate\":49.4942,\"cc\":\"EUR\"}]", Encoding.UTF8, "application/json")
        });
        using var client = new HttpClient(handler) { BaseAddress = new Uri("https://bank.gov.ua/test/") };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var provider = new NbuExchangeRateProvider(client, cache);

        Assert.Equal(49.4942m, await provider.GetHryvniaRateAsync("EUR", new DateOnly(2026, 11, 27)));
        Assert.Equal(49.4942m, await provider.GetHryvniaRateAsync("EUR", new DateOnly(2026, 11, 27)));
        Assert.Equal(1, handler.RequestCount);
        Assert.Contains("valcode=EUR&date=20261127", handler.LastUri);
    }

    [Fact]
    public async Task GetHryvniaRateAsync_ReturnsOneForHryvniaWithoutHttp()
    {
        using var client = new HttpClient(new StubHandler(_ => throw new InvalidOperationException()));
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var provider = new NbuExchangeRateProvider(client, cache);

        Assert.Equal(1m, await provider.GetHryvniaRateAsync("UAH", new DateOnly(2026, 11, 27)));
    }

    [Fact]
    public async Task GetHryvniaRateAsync_RejectsEmptyResponse()
    {
        using var client = new HttpClient(new StubHandler(_ => new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("[]") }))
        {
            BaseAddress = new Uri("https://nbu.test/")
        };
        using var cache = new MemoryCache(new MemoryCacheOptions());
        var provider = new NbuExchangeRateProvider(client, cache);

        var exception = await Assert.ThrowsAsync<ExchangeRateNotFoundException>(() => provider.GetHryvniaRateAsync("EUR", new DateOnly(2026, 11, 27)));

        Assert.Contains("No exchange rate is available", exception.Message);
        Assert.Contains("EUR", exception.Message);
        Assert.Contains("2026-11-27", exception.Message);
    }

    private sealed class StubHandler(Func<HttpRequestMessage, HttpResponseMessage> response) : HttpMessageHandler
    {
        public int RequestCount { get; private set; }
        public string LastUri { get; private set; } = string.Empty;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            RequestCount++;
            LastUri = request.RequestUri?.ToString() ?? string.Empty;
            return Task.FromResult(response(request));
        }
    }
}
