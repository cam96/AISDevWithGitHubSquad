namespace PgpFunctionApp.Services;

/// <summary>
/// Abstracts Azure Blob Storage operations to enable dependency injection and testability.
/// </summary>
public interface IBlobStorageService
{
    /// <summary>
    /// Lists all blob names in the specified container, optionally filtered by prefix.
    /// </summary>
    /// <param name="containerName">The name of the blob container.</param>
    /// <param name="prefix">An optional prefix filter for blob names.</param>
    /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
    /// <returns>A read-only list of blob names.</returns>
    Task<IReadOnlyList<string>> ListBlobNamesAsync(
        string containerName,
        string? prefix = null,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Downloads the content of a blob as a byte array.
    /// </summary>
    /// <param name="containerName">The name of the blob container.</param>
    /// <param name="blobName">The name of the blob to download.</param>
    /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
    /// <returns>The blob content as a byte array.</returns>
    Task<byte[]> DownloadBlobAsync(
        string containerName,
        string blobName,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Uploads content to a blob, creating the container if it does not exist.
    /// </summary>
    /// <param name="containerName">The name of the blob container.</param>
    /// <param name="blobName">The name of the blob to upload.</param>
    /// <param name="content">The content to upload.</param>
    /// <param name="contentType">The MIME content type of the blob.</param>
    /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
    Task UploadBlobAsync(
        string containerName,
        string blobName,
        byte[] content,
        string contentType = "application/octet-stream",
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Checks whether a blob exists in the specified container.
    /// </summary>
    /// <param name="containerName">The name of the blob container.</param>
    /// <param name="blobName">The name of the blob.</param>
    /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
    /// <returns><see langword="true"/> if the blob exists; otherwise, <see langword="false"/>.</returns>
    Task<bool> BlobExistsAsync(
        string containerName,
        string blobName,
        CancellationToken cancellationToken = default);
}
