namespace SplitwiseClone.Infrastructure.Services;

using Amazon.Runtime;
using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;
using SplitwiseClone.Application.Exceptions;
using SplitwiseClone.Application.Services;
using SplitwiseClone.Domain.Abstractions;

public sealed class S3FileStorageService(IOptions<StorageOptions> options, TimeProvider timeProvider) : IFileStorageService, IDisposable
{
    private IAmazonS3? _client;

    public Task<string> GetUploadUrlAsync(string key, string contentType, CancellationToken cancellationToken = default)
    {
        var settings = GetSettings();
        try
        {
            var request = new GetPreSignedUrlRequest
            {
                BucketName = settings.BucketName,
                Key = key,
                Verb = HttpVerb.PUT,
                ContentType = contentType,
                Expires = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(settings.UrlLifetimeMinutes)
            };
            return Task.FromResult(GetClient(settings).GetPreSignedURL(request));
        }
        catch (AmazonServiceException exception)
        {
            throw new FileStorageUnavailableException("The receipt storage service is unavailable.", exception);
        }
    }

    public async Task<FileStorageObjectInfo> GetObjectInfoAsync(string key, CancellationToken cancellationToken = default)
    {
        var settings = GetSettings();
        try
        {
            var client = GetClient(settings);
            var metadata = await client.GetObjectMetadataAsync(settings.BucketName, key, cancellationToken);
            if (metadata.ContentLength <= 0)
            {
                return new FileStorageObjectInfo(metadata.ContentLength, []);
            }

            using var response = await client.GetObjectAsync(new GetObjectRequest
            {
                BucketName = settings.BucketName,
                Key = key,
                ByteRange = new ByteRange(0, 11)
            }, cancellationToken);
            var header = new byte[12];
            var read = 0;
            while (read < header.Length)
            {
                var bytesRead = await response.ResponseStream.ReadAsync(header.AsMemory(read), cancellationToken);
                if (bytesRead == 0)
                {
                    break;
                }
                read += bytesRead;
            }

            return new FileStorageObjectInfo(metadata.ContentLength, header[..read]);
        }
        catch (AmazonS3Exception exception) when (exception.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return new FileStorageObjectInfo(0, []);
        }
        catch (AmazonServiceException exception)
        {
            throw new FileStorageUnavailableException("The receipt storage service is unavailable.", exception);
        }
    }

    public Task<string> GetDownloadUrlAsync(string key, string contentType, CancellationToken cancellationToken = default)
    {
        var settings = GetSettings();
        try
        {
            var request = new GetPreSignedUrlRequest
            {
                BucketName = settings.BucketName,
                Key = key,
                Verb = HttpVerb.GET,
                Expires = timeProvider.GetUtcNow().UtcDateTime.AddMinutes(settings.UrlLifetimeMinutes),
                ResponseHeaderOverrides = new ResponseHeaderOverrides { ContentType = contentType }
            };
            return Task.FromResult(GetClient(settings).GetPreSignedURL(request));
        }
        catch (AmazonServiceException exception)
        {
            throw new FileStorageUnavailableException("The receipt storage service is unavailable.", exception);
        }
    }

    public async Task DeleteAsync(string key, CancellationToken cancellationToken = default)
    {
        var settings = GetSettings();
        try
        {
            await GetClient(settings).DeleteObjectAsync(settings.BucketName, key, cancellationToken);
        }
        catch (AmazonServiceException exception)
        {
            throw new FileStorageUnavailableException("The receipt storage service is unavailable.", exception);
        }
    }

    public void Dispose() => _client?.Dispose();

    private StorageOptions GetSettings()
    {
        var settings = options.Value;
        if (string.IsNullOrWhiteSpace(settings.ServiceUrl) || string.IsNullOrWhiteSpace(settings.Region) ||
            string.IsNullOrWhiteSpace(settings.BucketName) || string.IsNullOrWhiteSpace(settings.AccessKeyId) ||
            string.IsNullOrWhiteSpace(settings.SecretAccessKey) || settings.UrlLifetimeMinutes <= 0)
        {
            throw new FileStorageUnavailableException("Receipt storage is not configured.");
        }

        return settings;
    }

    private IAmazonS3 GetClient(StorageOptions settings)
    {
        if (_client is not null)
        {
            return _client;
        }

        try
        {
            var config = new AmazonS3Config
            {
                ServiceURL = settings.ServiceUrl,
                AuthenticationRegion = settings.Region,
                ForcePathStyle = true,
                RequestChecksumCalculation = RequestChecksumCalculation.WHEN_REQUIRED,
                ResponseChecksumValidation = ResponseChecksumValidation.WHEN_REQUIRED
            };
            _client = new AmazonS3Client(new BasicAWSCredentials(settings.AccessKeyId, settings.SecretAccessKey), config);
            return _client;
        }
        catch (Exception exception)
        {
            throw new FileStorageUnavailableException("Receipt storage is not configured correctly.", exception);
        }
    }
}
