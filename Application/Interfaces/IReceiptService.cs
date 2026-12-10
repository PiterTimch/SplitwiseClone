namespace SplitwiseClone.Application.Interfaces;

using SplitwiseClone.Application.DTOs.Expenses;

public interface IReceiptService
{
    Task<ReceiptUploadUrlResponseDto> CreateUploadUrlAsync(int expenseId, int currentUserId, ReceiptUploadRequestDto request, CancellationToken cancellationToken = default);
    Task<ReceiptResponseDto> ConfirmUploadAsync(int expenseId, int currentUserId, ConfirmReceiptUploadDto request, CancellationToken cancellationToken = default);
    Task<ReceiptResponseDto> GetAsync(int expenseId, int currentUserId, CancellationToken cancellationToken = default);
    Task DeleteAsync(int expenseId, int currentUserId, CancellationToken cancellationToken = default);
}
