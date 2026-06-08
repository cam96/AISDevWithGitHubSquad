using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Logging;
using PgpFunctionApp.Services;
using System.Net;

namespace PgpFunctionApp.Functions;

/// <summary>
/// Azure Function that encrypts plaintext files from blob storage using PGP.
/// </summary>
public sealed class EncryptFunction
{
    /// <summary>The blob container containing plaintext files to encrypt.</summary>
    public const string InboxContainer = "encryptinbox";

    /// <summary>The blob container where encrypted output files are written.</summary>
    public const string OutboxContainer = "encryptedoutbox";

    /// <summary>The blob container where PGP keys are stored.</summary>
    public const string KeysContainer = "keys";

    /// <summary>The blob name for the PGP public key used for encryption.</summary>
    public const string PublicKeyBlobName = "public.asc";

    private readonly IPgpService _pgpService;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ILogger<EncryptFunction> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="EncryptFunction"/>.
    /// </summary>
    /// <param name="pgpService">The PGP service for encryption operations.</param>
    /// <param name="blobStorageService">The blob storage service for reading and writing files.</param>
    /// <param name="logger">The logger instance.</param>
    public EncryptFunction(
        IPgpService pgpService,
        IBlobStorageService blobStorageService,
        ILogger<EncryptFunction> logger)
    {
        _pgpService = pgpService;
        _blobStorageService = blobStorageService;
        _logger = logger;
    }

    /// <summary>
    /// Reads all plaintext files from <c>encryptinbox</c>, encrypts each with the stored PGP public key,
    /// and writes the encrypted output to <c>encryptedoutbox</c>.
    /// Files already ending with <c>.pgp</c> are skipped to avoid double-encryption.
    /// </summary>
    /// <param name="req">The incoming HTTP request.</param>
    /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
    /// <returns>200 OK with counts of encrypted and skipped files.</returns>
    [Function(nameof(EncryptFunction))]
    public async Task<HttpResponseData> RunAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "encrypt")] HttpRequestData req,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Encrypt function triggered.");

        var publicKey = await _blobStorageService.DownloadBlobAsync(KeysContainer, PublicKeyBlobName, cancellationToken);
        var blobs = await _blobStorageService.ListBlobNamesAsync(InboxContainer, cancellationToken: cancellationToken);

        var encrypted = 0;
        var skipped = 0;

        foreach (var blobName in blobs)
        {
            // Skip files that are already PGP-encrypted to prevent double-encryption.
            if (blobName.EndsWith(".pgp", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("Skipping already-encrypted file '{BlobName}'.", blobName);
                skipped++;
                continue;
            }

            var plaintext = await _blobStorageService.DownloadBlobAsync(InboxContainer, blobName, cancellationToken);
            var ciphertext = await _pgpService.EncryptAsync(plaintext, publicKey, cancellationToken);

            // Append .pgp extension to the output blob name to indicate it is PGP-encrypted.
            var outputBlobName = $"{blobName}.pgp";
            await _blobStorageService.UploadBlobAsync(OutboxContainer, outputBlobName, ciphertext, "application/pgp-encrypted", cancellationToken);

            _logger.LogInformation("Encrypted '{Input}' → '{Output}'.", blobName, outputBlobName);
            encrypted++;
        }

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(
            new { message = "Encryption complete.", encrypted, skipped },
            cancellationToken);

        return response;
    }
}
