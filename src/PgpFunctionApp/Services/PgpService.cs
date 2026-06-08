using PgpCore;

namespace PgpFunctionApp.Services;

/// <summary>
/// Implements PGP cryptographic operations using the PgpCore library.
/// PgpCore wraps BouncyCastle to provide a clean, stream-based PGP API.
/// </summary>
public sealed class PgpService : IPgpService
{
    /// <inheritdoc/>
    public async Task<(byte[] PublicKey, byte[] PrivateKey)> GenerateKeyPairAsync(
        string username,
        string passphrase,
        CancellationToken cancellationToken = default)
    {
        // PgpCore 5.7.0 GenerateKeyAsync only accepts file path strings.
        // Use temp files and read them back into memory so callers never deal with the file system.
        var publicKeyPath = Path.GetTempFileName();
        var privateKeyPath = Path.GetTempFileName();

        try
        {
            var pgp = new PGP();
            await pgp.GenerateKeyAsync(publicKeyPath, privateKeyPath, username, passphrase);

            var publicKey = await File.ReadAllBytesAsync(publicKeyPath, cancellationToken);
            var privateKey = await File.ReadAllBytesAsync(privateKeyPath, cancellationToken);

            return (publicKey, privateKey);
        }
        finally
        {
            // Always clean up temp files regardless of success or failure.
            if (File.Exists(publicKeyPath))
            {
                File.Delete(publicKeyPath);
            }

            if (File.Exists(privateKeyPath))
            {
                File.Delete(privateKeyPath);
            }
        }
    }

    /// <inheritdoc/>
    public async Task<byte[]> EncryptAsync(
        byte[] plaintext,
        byte[] publicKey,
        CancellationToken cancellationToken = default)
    {
        // EncryptionKeys with only the public key is the correct constructor for encryption-only operations.
        using var publicKeyStream = new MemoryStream(publicKey);
        var encryptionKeys = new EncryptionKeys(publicKeyStream);
        var pgp = new PGP(encryptionKeys);

        using var inputStream = new MemoryStream(plaintext);
        using var outputStream = new MemoryStream();
        await pgp.EncryptStreamAsync(inputStream, outputStream);

        return outputStream.ToArray();
    }

    /// <inheritdoc/>
    public async Task<byte[]> DecryptAsync(
        byte[] ciphertext,
        byte[] privateKey,
        string passphrase,
        CancellationToken cancellationToken = default)
    {
        // EncryptionKeys with private key + passphrase is required for decryption.
        using var privateKeyStream = new MemoryStream(privateKey);
        var encryptionKeys = new EncryptionKeys(privateKeyStream, passphrase);
        var pgp = new PGP(encryptionKeys);

        using var inputStream = new MemoryStream(ciphertext);
        using var outputStream = new MemoryStream();
        await pgp.DecryptStreamAsync(inputStream, outputStream);

        return outputStream.ToArray();
    }
}
