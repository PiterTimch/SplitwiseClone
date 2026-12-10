namespace SplitwiseClone.Application.DTOs.Expenses;

public sealed record ReceiptResponseDto(string Url, DateTimeOffset ExpiresAt, string ContentType, string FileName);

public sealed record ReceiptUploadRequestDto(string FileName, string ContentType);

public sealed record ReceiptUploadUrlResponseDto(string UploadUrl, string Key, DateTimeOffset ExpiresAt);

public sealed record ConfirmReceiptUploadDto(string Key, string FileName);
