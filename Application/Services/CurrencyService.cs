namespace SplitwiseClone.Application.Services;

using SplitwiseClone.Application.DTOs.Currencies;
using SplitwiseClone.Application.Exceptions;
using SplitwiseClone.Application.Interfaces;
using SplitwiseClone.Application.Interfaces.Repositories;

public sealed class CurrencyService(ICurrencyRepository currencies, IExchangeRateProvider exchangeRateProvider) : ICurrencyService
{
    public async Task<IReadOnlyList<CurrencyDto>> GetAllAsync(CancellationToken cancellationToken = default) =>
        (await currencies.GetAllAsync(cancellationToken)).Select(currency => new CurrencyDto(currency.Code, currency.Name)).ToList();

    public async Task<CurrencyConversionDto> ConvertAsync(ConvertCurrencyDto dto, CancellationToken cancellationToken = default)
    {
        var fromCode = dto.FromCurrency.ToUpperInvariant();
        var toCode = dto.ToCurrency.ToUpperInvariant();
        foreach (var code in new[] { fromCode, toCode }.Distinct())
        {
            if (await currencies.GetByCodeAsync(code, cancellationToken) is null)
                throw new CurrencyNotFoundException(code);
        }

        var kyivToday = GetKyivToday();
        var exchangeRate = fromCode == toCode
            ? 1m
            : decimal.Round(
                await exchangeRateProvider.GetHryvniaRateAsync(fromCode, kyivToday, cancellationToken) /
                await exchangeRateProvider.GetHryvniaRateAsync(toCode, kyivToday, cancellationToken),
                6,
                MidpointRounding.AwayFromZero);
        var convertedAmount = decimal.Round(dto.Amount * exchangeRate, 2, MidpointRounding.AwayFromZero);
        return new CurrencyConversionDto(dto.Amount, fromCode, exchangeRate, convertedAmount, toCode, kyivToday);
    }

    private static DateOnly GetKyivToday()
    {
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById("Europe/Kyiv"); }
        catch (TimeZoneNotFoundException) { zone = TimeZoneInfo.FindSystemTimeZoneById("FLE Standard Time"); }
        return DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, zone));
    }
}
