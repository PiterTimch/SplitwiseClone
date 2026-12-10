namespace SplitwiseClone.Domain.Abstractions;

public interface IFileStorageService
{
    Task<string> GetUploadUrlAsync(string key, string contentType, CancellationToken cancellationToken = default);
    Task<FileStorageObjectInfo> GetObjectInfoAsync(string key, CancellationToken cancellationToken = default);
    Task<string> GetDownloadUrlAsync(string key, string contentType, CancellationToken cancellationToken = default);
    Task DeleteAsync(string key, CancellationToken cancellationToken = default);
}

public sealed record FileStorageObjectInfo(long Length, byte[] Header);
