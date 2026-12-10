namespace SplitwiseClone.Application.Services;

using Microsoft.Extensions.Options;
using SplitwiseClone.Application.DTOs.Expenses;
using SplitwiseClone.Application.Exceptions;
using SplitwiseClone.Application.Interfaces;
using SplitwiseClone.Application.Interfaces.Repositories;
using SplitwiseClone.Domain.Abstractions;

public sealed class ReceiptService(
    IUnitOfWork unitOfWork,
    IFileStorageService fileStorage,
    IOptions<ReceiptOptions> options,
    TimeProvider timeProvider) : IReceiptService
{
    public async Task<ReceiptUploadUrlResponseDto> CreateUploadUrlAsync(int expenseId, int currentUserId, ReceiptUploadRequestDto request, CancellationToken cancellationToken = default)
    {
        await GetAuthorizedExpenseAsync(expenseId, currentUserId, cancellationToken);
        var extension = GetExtension(request.ContentType);
        if (string.IsNullOrWhiteSpace(request.FileName))
        {
            throw new FluentValidation.ValidationException("A file name is required.");
        }

        var key = $"receipts/{expenseId}/{Guid.NewGuid():N}{extension}";
        var expiresAt = timeProvider.GetUtcNow().AddMinutes(options.Value.UrlLifetimeMinutes);
        var url = await fileStorage.GetUploadUrlAsync(key, request.ContentType, cancellationToken);
        return new ReceiptUploadUrlResponseDto(url, key, expiresAt);
    }

    public async Task<ReceiptResponseDto> ConfirmUploadAsync(int expenseId, int currentUserId, ConfirmReceiptUploadDto request, CancellationToken cancellationToken = default)
    {
        var expense = await GetAuthorizedExpenseAsync(expenseId, currentUserId, cancellationToken);
        EnsureUploadKeyBelongsToExpense(request.Key, expenseId);

        var objectInfo = await fileStorage.GetObjectInfoAsync(request.Key, cancellationToken);
        var fileType = ReceiptFileType.Detect(objectInfo.Header);
        var expectedExtension = fileType?.Extension;
        var keyExtension = Path.GetExtension(request.Key);
        if (objectInfo.Length is <= 0 or > ReceiptOptions.MaximumFileSize || fileType is null || keyExtension != expectedExtension)
        {
            await TryDeleteAsync(request.Key);
            throw new FluentValidation.ValidationException("The uploaded object must be a valid JPEG, PNG, or WebP file no larger than 5 MB.");
        }

        var fileName = CleanFileName(request.FileName, fileType.Extension);
        var previousKey = expense.ReceiptKey;

        try
        {
            expense.ReceiptKey = request.Key;
            expense.ReceiptContentType = fileType.ContentType;
            expense.ReceiptFileName = fileName;
            unitOfWork.Expenses.Update(expense);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
        catch
        {
            await TryDeleteAsync(request.Key);
            throw;
        }

        if (previousKey is not null && previousKey != request.Key)
        {
            await fileStorage.DeleteAsync(previousKey, cancellationToken);
        }

        return await CreateResponseAsync(request.Key, fileType.ContentType, fileName, cancellationToken);
    }

    public async Task<ReceiptResponseDto> GetAsync(int expenseId, int currentUserId, CancellationToken cancellationToken = default)
    {
        var expense = await GetAuthorizedExpenseAsync(expenseId, currentUserId, cancellationToken);
        if (expense.ReceiptKey is null || expense.ReceiptContentType is null || expense.ReceiptFileName is null)
        {
            throw new EntityNotFoundException("Receipt", expenseId);
        }

        return await CreateResponseAsync(expense.ReceiptKey, expense.ReceiptContentType, expense.ReceiptFileName, cancellationToken);
    }

    public async Task DeleteAsync(int expenseId, int currentUserId, CancellationToken cancellationToken = default)
    {
        var expense = await GetAuthorizedExpenseAsync(expenseId, currentUserId, cancellationToken);
        if (expense.ReceiptKey is null)
        {
            throw new EntityNotFoundException("Receipt", expenseId);
        }

        await fileStorage.DeleteAsync(expense.ReceiptKey, cancellationToken);
        expense.ReceiptKey = null;
        expense.ReceiptContentType = null;
        expense.ReceiptFileName = null;
        unitOfWork.Expenses.Update(expense);
        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<Domain.Entities.Expense> GetAuthorizedExpenseAsync(int expenseId, int currentUserId, CancellationToken cancellationToken)
    {
        var expense = await unitOfWork.Expenses.GetByIdWithDetailsAsync(expenseId, cancellationToken)
            ?? throw new EntityNotFoundException("Expense", expenseId);
        var allowed = expense.CreatedByUserId == currentUserId || expense.Splits.Any(split => split.UserId == currentUserId);
        if (!allowed && expense.GroupId is int groupId)
        {
            var group = await unitOfWork.Groups.GetByIdWithDetailsAsync(groupId, cancellationToken);
            allowed = group?.Members.Any(member => member.UserId == currentUserId) == true;
        }

        if (!allowed)
        {
            throw new ReceiptAccessDeniedException(expenseId);
        }

        return expense;
    }

    private async Task<ReceiptResponseDto> CreateResponseAsync(string key, string contentType, string fileName, CancellationToken cancellationToken)
    {
        var expiresAt = timeProvider.GetUtcNow().AddMinutes(options.Value.UrlLifetimeMinutes);
        var url = await fileStorage.GetDownloadUrlAsync(key, contentType, cancellationToken);
        return new ReceiptResponseDto(url, expiresAt, contentType, fileName);
    }

    private static string GetExtension(string contentType) => contentType switch
    {
        "image/jpeg" => ".jpg",
        "image/png" => ".png",
        "image/webp" => ".webp",
        _ => throw new FluentValidation.ValidationException("Only JPEG, PNG, and WebP content types are allowed.")
    };

    private static void EnsureUploadKeyBelongsToExpense(string key, int expenseId)
    {
        var prefix = $"receipts/{expenseId}/";
        if (!key.StartsWith(prefix, StringComparison.Ordinal))
        {
            throw new FluentValidation.ValidationException("The upload key is invalid for this expense.");
        }

        var fileName = key[prefix.Length..];
        var extension = Path.GetExtension(fileName);
        var identifier = Path.GetFileNameWithoutExtension(fileName);
        if (fileName.Contains('/') || !Guid.TryParseExact(identifier, "N", out _) ||
            extension is not (".jpg" or ".png" or ".webp"))
        {
            throw new FluentValidation.ValidationException("The upload key is invalid for this expense.");
        }
    }

    private static string CleanFileName(string fileName, string extension)
    {
        if (string.IsNullOrWhiteSpace(fileName))
        {
            throw new FluentValidation.ValidationException("A file name is required.");
        }

        var safeName = Path.GetFileName(fileName.Replace('\\', '/'));
        safeName = new string(safeName.Where(character => !char.IsControl(character)).ToArray()).Trim();
        if (safeName.Length == 0)
        {
            safeName = $"receipt{extension}";
        }
        return safeName.Length > 255 ? safeName[^255..] : safeName;
    }

    private async Task TryDeleteAsync(string key)
    {
        try
        {
            await fileStorage.DeleteAsync(key, CancellationToken.None);
        }
        catch (Exception)
        {
        }
    }
}
