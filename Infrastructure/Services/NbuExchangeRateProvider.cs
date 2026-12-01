namespace SplitwiseClone.Infrastructure.Services;

using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Polly.Timeout;
using SplitwiseClone.Application.Exceptions;
using SplitwiseClone.Application.Interfaces;

public sealed class NbuOptions
{
    public string BaseAddress { get; set; } = "https://bank.gov.ua/NBUStatService/v1/statdirectory/exchange/";
}

public sealed class NbuExchangeRateProvider(HttpClient httpClient, IMemoryCache cache) : IExchangeRateProvider
{
    public async Task<decimal> GetHryvniaRateAsync(string currency, DateOnly date, CancellationToken cancellationToken = default)
    {
        currency = currency.ToUpperInvariant();
        if (currency == "UAH") return 1m;
        var key = $"nbu:{currency}:{date:yyyyMMdd}";
        if (cache.TryGetValue(key, out decimal cached)) return cached;
        var url = $"?valcode={Uri.EscapeDataString(currency)}&date={date:yyyyMMdd}&json";
        try
        {
            using var response = await httpClient.GetAsync(url, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
                throw new ExchangeRateNotFoundException($"No exchange rate is available for {currency} on {date:yyyy-MM-dd}.");
            if (!response.IsSuccessStatusCode)
                throw new ExchangeRateUnavailableException($"The NBU did not return an exchange rate for {currency} on {date:yyyy-MM-dd}.");
            var entries = await response.Content.ReadFromJsonAsync<List<NbuRate>>(cancellationToken: cancellationToken);
            var rate = entries?.FirstOrDefault(entry => entry.Currency.Equals(currency, StringComparison.OrdinalIgnoreCase))?.Rate;
            if (rate is null || rate <= 0m)
                throw new ExchangeRateNotFoundException($"No exchange rate is available for {currency} on {date:yyyy-MM-dd}.");
            cache.Set(key, rate.Value, new MemoryCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = date < GetKyivToday() ? TimeSpan.FromDays(30) : TimeSpan.FromMinutes(15)
            });
            return rate.Value;
        }
        catch (ExchangeRateUnavailableException) { throw; }
        catch (ExchangeRateNotFoundException) { throw; }
        catch (Exception exception) when (exception is HttpRequestException or JsonException or TimeoutRejectedException ||
            exception is TaskCanceledException && !cancellationToken.IsCancellationRequested)
        {
            throw new ExchangeRateUnavailableException($"The NBU exchange rate service is temporarily unavailable for {currency} on {date:yyyy-MM-dd}.", exception);
        }
    }

    private static DateOnly GetKyivToday()
    {
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Kyiv"); }
        catch (TimeZoneNotFoundException) { zone = TimeZoneInfo.FindSystemTimeZoneById("FLE Standard Time"); }
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
    }

    private sealed record NbuRate([property: JsonPropertyName("rate")] decimal Rate, [property: JsonPropertyName("cc")] string Currency);
}
