namespace SplitwiseClone.Application.Exceptions;

public sealed class ExchangeRateUnavailableException(string message, Exception? innerException = null) : Exception(message, innerException);
