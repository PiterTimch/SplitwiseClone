namespace SplitwiseClone.Application.Exceptions;

public sealed class CurrencyNotFoundException(string code) : Exception($"Currency {code} is not present in the currency catalog.");
