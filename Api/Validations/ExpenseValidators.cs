namespace SplitwiseClone.Api.Validations;

using FluentValidation;
using SplitwiseClone.Application.DTOs.Expenses;

public class CreateExpenseSplitDtoValidator : AbstractValidator<CreateExpenseSplitDto>
{
    public CreateExpenseSplitDtoValidator()
    {
        RuleFor(x => x.UserId).NotEmpty();
        RuleFor(x => x.PaidShare).Cascade(CascadeMode.Stop)
            .GreaterThanOrEqualTo(0)
            .Must(value => decimal.Round(value, 2) == value);
        RuleFor(x => x.SplitValue).GreaterThanOrEqualTo(0);
    }
}

public class CreateExpenseDtoValidator : AbstractValidator<CreateExpenseDto>
{
    public CreateExpenseDtoValidator()
    {
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.TotalCost).Cascade(CascadeMode.Stop)
            .GreaterThan(0)
            .Must(value => decimal.Round(value, 2) == value);
        RuleFor(x => x.GroupId).GreaterThan(0).When(x => x.GroupId.HasValue);
        RuleFor(x => x.Currency).Must(BeValidCurrency).When(x => x.Currency is not null)
            .WithMessage("Currency must be a three-letter ISO 4217 code.");
        RuleFor(x => x.Splits).Cascade(CascadeMode.Stop).NotNull().NotEmpty();
        RuleFor(x => x.SplitMode).IsInEnum();
        RuleForEach(x => x.Splits).SetValidator(new CreateExpenseSplitDtoValidator());
    }

    private static bool BeValidCurrency(string? currency) => currency is not null && currency.Length == 3 && currency.All(char.IsAsciiLetter);
}

public class UpdateExpenseDtoValidator : AbstractValidator<UpdateExpenseDto>
{
    public UpdateExpenseDtoValidator()
    {
        RuleFor(x => x.Description).NotEmpty().MaximumLength(500);
        RuleFor(x => x.TotalCost).Cascade(CascadeMode.Stop)
            .GreaterThan(0)
            .Must(value => decimal.Round(value, 2) == value);
        RuleFor(x => x.Splits).Cascade(CascadeMode.Stop).NotNull().NotEmpty();
        RuleFor(x => x.SplitMode).IsInEnum();
        RuleForEach(x => x.Splits).SetValidator(new CreateExpenseSplitDtoValidator());
    }
}
