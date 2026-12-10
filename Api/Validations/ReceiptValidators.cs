namespace SplitwiseClone.Api.Validations;

using FluentValidation;
using SplitwiseClone.Application.DTOs.Expenses;

public sealed class ReceiptUploadRequestDtoValidator : AbstractValidator<ReceiptUploadRequestDto>
{
    public ReceiptUploadRequestDtoValidator()
    {
        RuleFor(request => request.FileName).NotEmpty().MaximumLength(1024);
        RuleFor(request => request.ContentType)
            .Must(contentType => contentType is "image/jpeg" or "image/png" or "image/webp")
            .WithMessage("Only JPEG, PNG, and WebP content types are allowed.");
    }
}

public sealed class ConfirmReceiptUploadDtoValidator : AbstractValidator<ConfirmReceiptUploadDto>
{
    public ConfirmReceiptUploadDtoValidator()
    {
        RuleFor(request => request.Key).NotEmpty().MaximumLength(300);
        RuleFor(request => request.FileName).NotEmpty().MaximumLength(1024);
    }
}
