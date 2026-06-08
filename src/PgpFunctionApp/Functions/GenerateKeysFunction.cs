using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using PgpFunctionApp.Services;
using System.Net;

namespace PgpFunctionApp.Functions;

/// <summary>
/// Azure Function that generates a PGP key pair and stores it in blob storage.
/// </summary>
public sealed class GenerateKeysFunction
{
    /// <summary>The blob container name where PGP keys are stored.</summary>
    public const string KeysContainer = "keys";

    /// <summary>The blob name for the ASCII-armored public key.</summary>
    public const string PublicKeyBlobName = "public.asc";

    /// <summary>The blob name for the ASCII-armored private key.</summary>
    public const string PrivateKeyBlobName = "private.asc";

    private readonly IPgpService _pgpService;
    private readonly IBlobStorageService _blobStorageService;
    private readonly IConfiguration _configuration;
    private readonly ILogger<GenerateKeysFunction> _logger;

    /// <summary>
    /// Initializes a new instance of <see cref="GenerateKeysFunction"/>.
    /// </summary>
    /// <param name="pgpService">The PGP service for key generation.</param>
    /// <param name="blobStorageService">The blob storage service for persisting keys.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <param name="logger">The logger instance.</param>
    public GenerateKeysFunction(
        IPgpService pgpService,
        IBlobStorageService blobStorageService,
        IConfiguration configuration,
        ILogger<GenerateKeysFunction> logger)
    {
        _pgpService = pgpService;
        _blobStorageService = blobStorageService;
        _configuration = configuration;
        _logger = logger;
    }

    /// <summary>
    /// Generates a new PGP key pair and writes both keys to the <c>keys</c> blob container.
    /// </summary>
    /// <param name="req">The incoming HTTP request.</param>
    /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
    /// <returns>200 OK with key blob names on success.</returns>
    [Function(nameof(GenerateKeysFunction))]
    public async Task<HttpResponseData> RunAsync(
        [HttpTrigger(AuthorizationLevel.Function, "post", Route = "generate-keys")] HttpRequestData req,
        CancellationToken cancellationToken)
    {
        _logger.LogInformation("GenerateKeys function triggered.");

        // Username defaults to a generic identity if not configured.
        var username = _configuration["PGP_USERNAME"] ?? "pgp@example.com";

        // Passphrase is required — the private key cannot be stored unprotected.
        var passphrase = _configuration["PGP_PASSPHRASE"]
            ?? throw new InvalidOperationException("PGP_PASSPHRASE configuration is required.");

        var (publicKey, privateKey) = await _pgpService.GenerateKeyPairAsync(username, passphrase, cancellationToken);

        await _blobStorageService.UploadBlobAsync(KeysContainer, PublicKeyBlobName, publicKey, "text/plain", cancellationToken);
        await _blobStorageService.UploadBlobAsync(KeysContainer, PrivateKeyBlobName, privateKey, "text/plain", cancellationToken);

        _logger.LogInformation(
            "PGP key pair generated and stored in '{Container}' container.",
            KeysContainer);

        var response = req.CreateResponse(HttpStatusCode.OK);
        await response.WriteAsJsonAsync(
            new
            {
                message = "PGP key pair generated successfully.",
                publicKeyBlob = PublicKeyBlobName,
                privateKeyBlob = PrivateKeyBlobName
            },
            cancellationToken);

        return response;
    }
}
