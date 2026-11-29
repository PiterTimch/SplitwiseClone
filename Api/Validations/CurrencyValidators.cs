namespace SplitwiseClone.Api.Validations;

using FluentValidation;
using SplitwiseClone.Application.DTOs.Currencies;

public sealed class ConvertCurrencyDtoValidator : AbstractValidator<ConvertCurrencyDto>
{
    public ConvertCurrencyDtoValidator()
    {
        RuleFor(dto => dto.FromCurrency).NotEmpty().Length(3).Must(BeCurrencyCode)
            .WithMessage("FromCurrency must be a three-letter ISO 4217 code.");
        RuleFor(dto => dto.ToCurrency).NotEmpty().Length(3).Must(BeCurrencyCode)
            .WithMessage("ToCurrency must be a three-letter ISO 4217 code.");
        RuleFor(dto => dto.Amount).GreaterThan(0m)
            .Must(amount => decimal.Round(amount, 2) == amount)
            .WithMessage("Amount must be positive and have no more than two decimal places.");
    }

    private static bool BeCurrencyCode(string? value) => value is not null && value.All(char.IsAsciiLetter);
}
