using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;

namespace PgpFunctionApp.Services;

/// <summary>
/// Implements Azure Blob Storage operations using the Azure.Storage.Blobs SDK v12.
/// </summary>
public sealed class BlobStorageService : IBlobStorageService
{
    private readonly BlobServiceClient _blobServiceClient;

    /// <summary>
    /// Initializes a new instance of <see cref="BlobStorageService"/>.
    /// </summary>
    /// <param name="blobServiceClient">The Azure Blob Storage service client.</param>
    public BlobStorageService(BlobServiceClient blobServiceClient)
    {
        _blobServiceClient = blobServiceClient;
    }

    /// <inheritdoc/>
    public async Task<IReadOnlyList<string>> ListBlobNamesAsync(
        string containerName,
        string? prefix = null,
        CancellationToken cancellationToken = default)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
        var names = new List<string>();

        await foreach (var blob in containerClient.GetBlobsAsync(prefix: prefix, cancellationToken: cancellationToken))
        {
            names.Add(blob.Name);
        }

        return names.AsReadOnly();
    }

    /// <inheritdoc/>
    public async Task<byte[]> DownloadBlobAsync(
        string containerName,
        string blobName,
        CancellationToken cancellationToken = default)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
        var blobClient = containerClient.GetBlobClient(blobName);

        using var stream = new MemoryStream();
        await blobClient.DownloadToAsync(stream, cancellationToken);

        return stream.ToArray();
    }

    /// <inheritdoc/>
    public async Task UploadBlobAsync(
        string containerName,
        string blobName,
        byte[] content,
        string contentType = "application/octet-stream",
        CancellationToken cancellationToken = default)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);

        // Ensure the container exists before uploading.
        await containerClient.CreateIfNotExistsAsync(cancellationToken: cancellationToken);

        var blobClient = containerClient.GetBlobClient(blobName);
        using var stream = new MemoryStream(content);

        var options = new BlobUploadOptions
        {
            HttpHeaders = new BlobHttpHeaders { ContentType = contentType }
        };

        await blobClient.UploadAsync(stream, options, cancellationToken);
    }

    /// <inheritdoc/>
    public async Task<bool> BlobExistsAsync(
        string containerName,
        string blobName,
        CancellationToken cancellationToken = default)
    {
        var containerClient = _blobServiceClient.GetBlobContainerClient(containerName);
        var blobClient = containerClient.GetBlobClient(blobName);

        var response = await blobClient.ExistsAsync(cancellationToken);

        return response.Value;
    }
}
