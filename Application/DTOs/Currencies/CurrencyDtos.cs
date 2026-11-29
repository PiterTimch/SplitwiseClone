namespace SplitwiseClone.Application.DTOs.Currencies;

public record CurrencyDto(string Code, string Name);

public record ConvertCurrencyDto(string FromCurrency, decimal Amount, string ToCurrency);

public record CurrencyConversionDto(decimal OriginalAmount, string OriginalCurrency, decimal ExchangeRate, decimal ConvertedAmount, string ConvertedCurrency, DateOnly RateDate);
