using NUnit.Framework;
using PgpFunctionApp.Services;
using System.Text;

namespace PgpFunctionApp.Tests.Services;

/// <summary>Unit tests for <see cref="PgpService"/> using real PgpCore operations.</summary>
[TestFixture]
[Category("Unit")]
public sealed class PgpServiceTests
{
    private PgpService _sut = null!;
    private byte[] _publicKey = null!;
    private byte[] _privateKey = null!;
    private const string Passphrase = "test-passphrase";
    private const string Username = "test@example.com";

    [SetUp]
    public async Task SetUpAsync()
    {
        _sut = new PgpService();
        // Generate a key pair once per test for isolation
        (_publicKey, _privateKey) = await _sut.GenerateKeyPairAsync(Username, Passphrase);
    }

    [Test]
    public async Task GenerateKeyPairAsync_WhenCalled_ReturnsNonEmptyPublicKey()
    {
        // Act
        var (publicKey, _) = await _sut.GenerateKeyPairAsync(Username, Passphrase);

        // Assert
        Assert.That(publicKey, Is.Not.Empty);
    }

    [Test]
    public async Task GenerateKeyPairAsync_WhenCalled_ReturnsNonEmptyPrivateKey()
    {
        // Act
        var (_, privateKey) = await _sut.GenerateKeyPairAsync(Username, Passphrase);

        // Assert
        Assert.That(privateKey, Is.Not.Empty);
    }

    [Test]
    public async Task GenerateKeyPairAsync_WhenCalled_PublicKeyIsAsciiArmored()
    {
        // Act
        var (publicKey, _) = await _sut.GenerateKeyPairAsync(Username, Passphrase);

        // Assert — PGP ASCII armor always starts with "-----BEGIN PGP PUBLIC KEY BLOCK-----"
        var publicKeyText = Encoding.ASCII.GetString(publicKey);
        Assert.That(publicKeyText, Does.StartWith("-----BEGIN PGP PUBLIC KEY BLOCK-----"));
    }

    [Test]
    public async Task EncryptAsync_WhenPlaintextProvided_ReturnsNonEmptyCiphertext()
    {
        // Arrange
        var plaintext = Encoding.UTF8.GetBytes("Hello, PGP!");

        // Act
        var ciphertext = await _sut.EncryptAsync(plaintext, _publicKey);

        // Assert
        Assert.That(ciphertext, Is.Not.Empty);
    }

    [Test]
    public async Task EncryptAsync_WhenPlaintextProvided_ReturnsDifferentContentFromInput()
    {
        // Arrange
        var plaintext = Encoding.UTF8.GetBytes("Sensitive data");

        // Act
        var ciphertext = await _sut.EncryptAsync(plaintext, _publicKey);

        // Assert
        Assert.That(ciphertext, Is.Not.EqualTo(plaintext));
    }

    [Test]
    public async Task DecryptAsync_WhenValidCiphertextProvided_ReturnsOriginalPlaintext()
    {
        // Arrange
        var original = Encoding.UTF8.GetBytes("Round-trip test");
        var ciphertext = await _sut.EncryptAsync(original, _publicKey);

        // Act
        var decrypted = await _sut.DecryptAsync(ciphertext, _privateKey, Passphrase);

        // Assert
        Assert.That(decrypted, Is.EqualTo(original));
    }

    [Test]
    public async Task EncryptAndDecrypt_RoundTrip_PreservesLargeBinaryContent()
    {
        // Arrange — simulate a realistic file
        var original = new byte[4096];
        new Random(42).NextBytes(original);
        var ciphertext = await _sut.EncryptAsync(original, _publicKey);

        // Act
        var decrypted = await _sut.DecryptAsync(ciphertext, _privateKey, Passphrase);

        // Assert
        Assert.That(decrypted, Is.EqualTo(original));
    }
}
