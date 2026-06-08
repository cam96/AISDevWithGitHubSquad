namespace PgpFunctionApp.Services;

/// <summary>
/// Defines PGP cryptographic operations for key generation, encryption, and decryption.
/// PgpCore (https://github.com/mattosaurus/PGPCore) is used as the underlying implementation.
/// </summary>
public interface IPgpService
{
    /// <summary>
    /// Generates a new PGP key pair and returns the ASCII-armored public and private keys.
    /// </summary>
    /// <param name="username">The identity to associate with the key pair (e.g., an email address).</param>
    /// <param name="passphrase">The passphrase used to protect the private key.</param>
    /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
    /// <returns>A tuple containing the ASCII-armored public key and private key as byte arrays.</returns>
    /// <example>
    /// <code>
    /// var (publicKey, privateKey) = await pgpService.GenerateKeyPairAsync("user@example.com", "secret");
    /// </code>
    /// </example>
    Task<(byte[] PublicKey, byte[] PrivateKey)> GenerateKeyPairAsync(
        string username,
        string passphrase,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Encrypts plaintext bytes using a PGP public key.
    /// </summary>
    /// <param name="plaintext">The raw bytes to encrypt.</param>
    /// <param name="publicKey">The ASCII-armored PGP public key bytes.</param>
    /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
    /// <returns>The PGP-encrypted bytes in ASCII-armored format.</returns>
    Task<byte[]> EncryptAsync(
        byte[] plaintext,
        byte[] publicKey,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Decrypts PGP-encrypted bytes using a private key and its passphrase.
    /// </summary>
    /// <param name="ciphertext">The PGP-encrypted bytes to decrypt.</param>
    /// <param name="privateKey">The ASCII-armored PGP private key bytes.</param>
    /// <param name="passphrase">The passphrase protecting the private key.</param>
    /// <param name="cancellationToken">A token to observe for cancellation requests.</param>
    /// <returns>The decrypted plaintext bytes.</returns>
    Task<byte[]> DecryptAsync(
        byte[] ciphertext,
        byte[] privateKey,
        string passphrase,
        CancellationToken cancellationToken = default);
}
