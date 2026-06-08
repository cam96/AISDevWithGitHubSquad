using Azure.Core.Serialization;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using NUnit.Framework;
using PgpFunctionApp.Functions;
using PgpFunctionApp.Services;
using PgpFunctionApp.Tests.Helpers;
using System.Net;
using System.Text.Json;

namespace PgpFunctionApp.Tests.Functions;

/// <summary>Unit tests for <see cref="GenerateKeysFunction"/>.</summary>
[TestFixture]
[Category("Unit")]
public sealed class GenerateKeysFunctionTests
{
    private Mock<IPgpService> _mockPgpService = null!;
    private Mock<IBlobStorageService> _mockBlobStorageService = null!;
    private Mock<IConfiguration> _mockConfiguration = null!;
    private Mock<ILogger<GenerateKeysFunction>> _mockLogger = null!;
    private Mock<FunctionContext> _mockFunctionContext = null!;
    private GenerateKeysFunction _sut = null!;

    [SetUp]
    public void SetUp()
    {
        _mockPgpService = new Mock<IPgpService>();
        _mockBlobStorageService = new Mock<IBlobStorageService>();
        _mockConfiguration = new Mock<IConfiguration>();
        _mockLogger = new Mock<ILogger<GenerateKeysFunction>>();
        _mockFunctionContext = new Mock<FunctionContext>();

        var serviceProvider = new ServiceCollection()
            .AddOptions()
            .Configure<WorkerOptions>(o => o.Serializer = new JsonObjectSerializer())
            .BuildServiceProvider();
        _mockFunctionContext.Setup(c => c.InstanceServices).Returns(serviceProvider);

        _sut = new GenerateKeysFunction(
            _mockPgpService.Object,
            _mockBlobStorageService.Object,
            _mockConfiguration.Object,
            _mockLogger.Object);
    }

    [Test]
    public async Task RunAsync_WhenValidConfiguration_GeneratesAndStoresKeyPair()
    {
        // Arrange
        var publicKey = new byte[] { 1, 2, 3 };
        var privateKey = new byte[] { 4, 5, 6 };

        _mockConfiguration.Setup(c => c["PGP_USERNAME"]).Returns("user@test.com");
        _mockConfiguration.Setup(c => c["PGP_PASSPHRASE"]).Returns("secret");
        _mockPgpService
            .Setup(s => s.GenerateKeyPairAsync("user@test.com", "secret", It.IsAny<CancellationToken>()))
            .ReturnsAsync((publicKey, privateKey));

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act
        var response = await _sut.RunAsync(request, CancellationToken.None);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        _mockBlobStorageService.Verify(
            s => s.UploadBlobAsync(GenerateKeysFunction.KeysContainer, GenerateKeysFunction.PublicKeyBlobName, publicKey, "text/plain", It.IsAny<CancellationToken>()),
            Times.Once);

        _mockBlobStorageService.Verify(
            s => s.UploadBlobAsync(GenerateKeysFunction.KeysContainer, GenerateKeysFunction.PrivateKeyBlobName, privateKey, "text/plain", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task RunAsync_WhenUsernameNotConfigured_DefaultsToFallbackUsername()
    {
        // Arrange
        _mockConfiguration.Setup(c => c["PGP_USERNAME"]).Returns((string?)null);
        _mockConfiguration.Setup(c => c["PGP_PASSPHRASE"]).Returns("secret");
        _mockPgpService
            .Setup(s => s.GenerateKeyPairAsync("pgp@example.com", "secret", It.IsAny<CancellationToken>()))
            .ReturnsAsync((new byte[] { 1 }, new byte[] { 2 }));

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act
        var response = await _sut.RunAsync(request, CancellationToken.None);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        _mockPgpService.Verify(
            s => s.GenerateKeyPairAsync("pgp@example.com", "secret", It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public void RunAsync_WhenPassphraseNotConfigured_ThrowsInvalidOperationException()
    {
        // Arrange
        _mockConfiguration.Setup(c => c["PGP_USERNAME"]).Returns("user@test.com");
        _mockConfiguration.Setup(c => c["PGP_PASSPHRASE"]).Returns((string?)null);

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act & Assert
        Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _sut.RunAsync(request, CancellationToken.None));
    }

    [Test]
    public async Task RunAsync_WhenCalled_ResponseBodyContainsKeyBlobNames()
    {
        // Arrange
        _mockConfiguration.Setup(c => c["PGP_USERNAME"]).Returns("user@test.com");
        _mockConfiguration.Setup(c => c["PGP_PASSPHRASE"]).Returns("secret");
        _mockPgpService
            .Setup(s => s.GenerateKeyPairAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync((new byte[] { 1 }, new byte[] { 2 }));

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act
        var response = await _sut.RunAsync(request, CancellationToken.None);

        // Assert
        response.Body.Seek(0, SeekOrigin.Begin);
        var json = await JsonSerializer.DeserializeAsync<JsonElement>(response.Body);
        Assert.That(json.GetProperty("publicKeyBlob").GetString(), Is.EqualTo(GenerateKeysFunction.PublicKeyBlobName));
        Assert.That(json.GetProperty("privateKeyBlob").GetString(), Is.EqualTo(GenerateKeysFunction.PrivateKeyBlobName));
    }
}
