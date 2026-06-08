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

/// <summary>Unit tests for <see cref="DecryptFunction"/>.</summary>
[TestFixture]
[Category("Unit")]
public sealed class DecryptFunctionTests
{
    private Mock<IPgpService> _mockPgpService = null!;
    private Mock<IBlobStorageService> _mockBlobStorageService = null!;
    private Mock<IConfiguration> _mockConfiguration = null!;
    private Mock<ILogger<DecryptFunction>> _mockLogger = null!;
    private Mock<FunctionContext> _mockFunctionContext = null!;
    private DecryptFunction _sut = null!;

    private static readonly byte[] PrivateKeyBytes = new byte[] { 7, 8 };
    private static readonly byte[] DecryptedBytes = new byte[] { 9, 10 };

    [SetUp]
    public void SetUp()
    {
        _mockPgpService = new Mock<IPgpService>();
        _mockBlobStorageService = new Mock<IBlobStorageService>();
        _mockConfiguration = new Mock<IConfiguration>();
        _mockLogger = new Mock<ILogger<DecryptFunction>>();
        _mockFunctionContext = new Mock<FunctionContext>();

        var serviceProvider = new ServiceCollection()
            .AddOptions()
            .Configure<WorkerOptions>(o => o.Serializer = new JsonObjectSerializer())
            .BuildServiceProvider();
        _mockFunctionContext.Setup(c => c.InstanceServices).Returns(serviceProvider);

        _sut = new DecryptFunction(
            _mockPgpService.Object,
            _mockBlobStorageService.Object,
            _mockConfiguration.Object,
            _mockLogger.Object);

        _mockConfiguration.Setup(c => c["PGP_PASSPHRASE"]).Returns("secret");

        _mockBlobStorageService
            .Setup(s => s.DownloadBlobAsync(DecryptFunction.KeysContainer, DecryptFunction.PrivateKeyBlobName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(PrivateKeyBytes);

        _mockPgpService
            .Setup(s => s.DecryptAsync(It.IsAny<byte[]>(), PrivateKeyBytes, "secret", It.IsAny<CancellationToken>()))
            .ReturnsAsync(DecryptedBytes);
    }

    [Test]
    public void RunAsync_WhenPassphraseNotConfigured_ThrowsInvalidOperationException()
    {
        // Arrange
        _mockConfiguration.Setup(c => c["PGP_PASSPHRASE"]).Returns((string?)null);

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act & Assert
        Assert.ThrowsAsync<InvalidOperationException>(
            async () => await _sut.RunAsync(request, CancellationToken.None));
    }

    [Test]
    public async Task RunAsync_WhenNoFilesExist_ReturnsZeroDecryptedAndZeroSkipped()
    {
        // Arrange
        _mockBlobStorageService
            .Setup(s => s.ListBlobNamesAsync(DecryptFunction.InboxContainer, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act
        var response = await _sut.RunAsync(request, CancellationToken.None);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var json = await ReadResponseJsonAsync(response);
        Assert.That(json.GetProperty("decrypted").GetInt32(), Is.EqualTo(0));
        Assert.That(json.GetProperty("skipped").GetInt32(), Is.EqualTo(0));
    }

    [Test]
    public async Task RunAsync_WhenPgpFilesExist_DecryptsAllFiles()
    {
        // Arrange
        _mockBlobStorageService
            .Setup(s => s.ListBlobNamesAsync(DecryptFunction.InboxContainer, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "file1.txt.pgp", "file2.dat.pgp" });

        _mockBlobStorageService
            .Setup(s => s.DownloadBlobAsync(DecryptFunction.InboxContainer, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new byte[] { 99 });

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act
        var response = await _sut.RunAsync(request, CancellationToken.None);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var json = await ReadResponseJsonAsync(response);
        Assert.That(json.GetProperty("decrypted").GetInt32(), Is.EqualTo(2));
        Assert.That(json.GetProperty("skipped").GetInt32(), Is.EqualTo(0));
    }

    [Test]
    public async Task RunAsync_WhenMixedFilesExist_SkipsNonPgpFilesAndDecryptsRest()
    {
        // Arrange
        _mockBlobStorageService
            .Setup(s => s.ListBlobNamesAsync(DecryptFunction.InboxContainer, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "encrypted.pgp", "plaintext.txt", "another.pgp" });

        _mockBlobStorageService
            .Setup(s => s.DownloadBlobAsync(DecryptFunction.InboxContainer, It.IsIn("encrypted.pgp", "another.pgp"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new byte[] { 11 });

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act
        var response = await _sut.RunAsync(request, CancellationToken.None);

        // Assert
        var json = await ReadResponseJsonAsync(response);
        Assert.That(json.GetProperty("decrypted").GetInt32(), Is.EqualTo(2));
        Assert.That(json.GetProperty("skipped").GetInt32(), Is.EqualTo(1));
    }

    [Test]
    public async Task RunAsync_WhenFileDecrypted_OutputBlobNameStripsExtension()
    {
        // Arrange
        _mockBlobStorageService
            .Setup(s => s.ListBlobNamesAsync(DecryptFunction.InboxContainer, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "document.txt.pgp" });

        _mockBlobStorageService
            .Setup(s => s.DownloadBlobAsync(DecryptFunction.InboxContainer, "document.txt.pgp", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new byte[] { 55 });

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act
        await _sut.RunAsync(request, CancellationToken.None);

        // Assert — Path.GetFileNameWithoutExtension("document.txt.pgp") == "document.txt"
        _mockBlobStorageService.Verify(
            s => s.UploadBlobAsync(
                DecryptFunction.OutboxContainer,
                "document.txt",
                DecryptedBytes,
                "application/octet-stream",
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static async Task<JsonElement> ReadResponseJsonAsync(HttpResponseData response)
    {
        response.Body.Seek(0, SeekOrigin.Begin);
        return await JsonSerializer.DeserializeAsync<JsonElement>(response.Body);
    }
}
