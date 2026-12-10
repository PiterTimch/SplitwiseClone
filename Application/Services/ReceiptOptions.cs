namespace SplitwiseClone.Application.Services;

public sealed class ReceiptOptions
{
    public const long MaximumFileSize = 5 * 1024 * 1024;
    public int UrlLifetimeMinutes { get; set; } = 15;
}
