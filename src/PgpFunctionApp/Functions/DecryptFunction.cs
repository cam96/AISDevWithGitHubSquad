using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PgpFunctionApp.Services;
using System.Net;

namespace PgpFunctionApp.Functions;

/// <summary>
/// Azure Function that decrypts PGP-encrypted files from blob storage.
/// </summary>
public sealed class DecryptFunction
{
    /// <summary>The blob container containing PGP-encrypted files to decrypt.</summary>
    public const string InboxContainer = "decryptinbox";

    /// <summary>The blob container where decrypted output files are written.</summary>
    public const string OutboxContainer = "decryptoutbox";

    /// <summary>The blob container where PGP keys are stored.</summary>
    public const string KeysContainer = "keys";

    /// <summary>The blob name for the PGP private key used for decryption.</summary>
    public const string PrivateKeyBlobName = "private.asc";

    private readonly IPgpService _pgpService;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<DecryptFunction> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="DecryptFunction"/>.
    /// </summary>
    /// <param name="pgpService">The PGP service for decryption operations.</param>
    /// <param name="blobStorageService">The blob storage service for reading and writing files.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="logger">The logger instance.</param>
    public DecryptFunction(
        IPgpService pgpService,
        IBlobStorageService blobStorageService,
        IConfiguration configuration,
        ILogger<DecryptFunction> logger)
    {
        _pgpService = pgpService;
        _blobStorageService = blobStorageService;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Reads all <c>.pgp</c> files from <c>decryptinbox</c>, decrypts each with the stored PGP private key,
    /// and writes the decrypted output to <c>decryptoutbox</c>.
    /// Non-<c>.pgp</c> files are skipped.
    /// </summary>
    /// <param name="req">The incoming HTTP request.</param>
    /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
    /// <returns>200 OK with counts of decrypted and skipped files.</returns>
    [Function(nameof(DecryptFunction))]
    public async Task<HttpResponseData> RunAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "decrypt")] HttpRequestData req,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("Decrypt function triggered.");

        // Passphrase is required to unlock the private key.
        var passphrase = _configuration["PGP_PASSPHRASE"]
            ?? throw new InvalidOperationException("PGP_PASSPHRASE configuration is required.");

        var privateKey = await _blobStorageService.DownloadBlobAsync(KeysContainer, PrivateKeyBlobName, cancellationToken);
        var blobs = await _blobStorageService.ListBlobNamesAsync(InboxContainer, cancellationToken: cancellationToken);

        var decrypted = 0;
        var skipped = 0;

        foreach (var blobName in blobs)
        {
            // Only process files with the .pgp extension.
            if (!blobName.EndsWith(".pgp", StringComparison.OrdinalIgnoreCase))
            {
                _logger.LogDebug("Skipping non-PGP file '{BlobName}'.", blobName);
                skipped++;
                continue;
            }

            var ciphertext = await _blobStorageService.DownloadBlobAsync(InboxContainer, blobName, cancellationToken);
            var plaintext = await _pgpService.DecryptAsync(ciphertext, privateKey, passphrase, cancellationToken);

            // Remove the .pgp extension to restore the original file name.
            var outputBlobName = Path.GetFileNameWithoutExtension(blobName);
            await _blobStorageService.UploadBlobAsync(OutboxContainer, outputBlobName, plaintext, "application/octet-stream", cancellationToken);

            _logger.LogInformation("Decrypted '{Input}' → '{Output}'.", blobName, outputBlobName);
            decrypted++;
        }

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(
            new { message = "Decryption complete.", decrypted, skipped },
            cancellationToken);

        return response;
    }
}
