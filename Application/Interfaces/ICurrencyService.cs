namespace SplitwiseClone.Application.Interfaces;

using SplitwiseClone.Application.DTOs.Currencies;

public interface ICurrencyService
{
    Task<IReadOnlyList<CurrencyDto>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<CurrencyConversionDto> ConvertAsync(ConvertCurrencyDto dto, CancellationToken cancellationToken = default);
}
