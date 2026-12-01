namespace SplitwiseClone.Application.Interfaces;

public interface IExchangeRateProvider
{
    Task<decimal> GetHryvniaRateAsync(string currency, DateOnly date, CancellationToken cancellationToken = default);
}
