using Azure.Core.Serialization;
using Microsoft.Azure.Functions.Worker;
using Microsoft.Azure.Functions.Worker.Http;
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

/// <summary>Unit tests for <see cref="EncryptFunction"/>.</summary>
[TestFixture]
[Category("Unit")]
public sealed class EncryptFunctionTests
{
    private Mock<IPgpService> _mockPgpService = null!;
    private Mock<IBlobStorageService> _mockBlobStorageService = null!;
    private Mock<ILogger<EncryptFunction>> _mockLogger = null!;
    private Mock<FunctionContext> _mockFunctionContext = null!;
    private EncryptFunction _sut = null!;

    private static readonly byte[] PublicKeyBytes = new byte[] { 10, 20 };
    private static readonly byte[] EncryptedBytes = new byte[] { 30, 40 };

    [SetUp]
    public void SetUp()
    {
        _mockPgpService = new Mock<IPgpService>();
        _mockBlobStorageService = new Mock<IBlobStorageService>();
        _mockLogger = new Mock<ILogger<EncryptFunction>>();
        _mockFunctionContext = new Mock<FunctionContext>();

        var serviceProvider = new ServiceCollection()
            .AddOptions()
            .Configure<WorkerOptions>(o => o.Serializer = new JsonObjectSerializer())
            .BuildServiceProvider();
        _mockFunctionContext.Setup(c => c.InstanceServices).Returns(serviceProvider);

        _sut = new EncryptFunction(
            _mockPgpService.Object,
            _mockBlobStorageService.Object,
            _mockLogger.Object);

        _mockBlobStorageService
            .Setup(s => s.DownloadBlobAsync(EncryptFunction.KeysContainer, EncryptFunction.PublicKeyBlobName, It.IsAny<CancellationToken>()))
            .ReturnsAsync(PublicKeyBytes);

        _mockPgpService
            .Setup(s => s.EncryptAsync(It.IsAny<byte[]>(), PublicKeyBytes, It.IsAny<CancellationToken>()))
            .ReturnsAsync(EncryptedBytes);
    }

    [Test]
    public async Task RunAsync_WhenNoFilesExist_ReturnsZeroEncryptedAndZeroSkipped()
    {
        // Arrange
        _mockBlobStorageService
            .Setup(s => s.ListBlobNamesAsync(EncryptFunction.InboxContainer, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Array.Empty<string>());

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act
        var response = await _sut.RunAsync(request, CancellationToken.None);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var json = await ReadResponseJsonAsync(response);
        Assert.That(json.GetProperty("encrypted").GetInt32(), Is.EqualTo(0));
        Assert.That(json.GetProperty("skipped").GetInt32(), Is.EqualTo(0));
    }

    [Test]
    public async Task RunAsync_WhenPlaintextFilesExist_EncryptsAllFiles()
    {
        // Arrange
        var blobNames = new[] { "file1.txt", "file2.dat" };
        _mockBlobStorageService
            .Setup(s => s.ListBlobNamesAsync(EncryptFunction.InboxContainer, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(blobNames);

        _mockBlobStorageService
            .Setup(s => s.DownloadBlobAsync(EncryptFunction.InboxContainer, It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new byte[] { 1, 2, 3 });

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act
        var response = await _sut.RunAsync(request, CancellationToken.None);

        // Assert
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));
        var json = await ReadResponseJsonAsync(response);
        Assert.That(json.GetProperty("encrypted").GetInt32(), Is.EqualTo(2));
        Assert.That(json.GetProperty("skipped").GetInt32(), Is.EqualTo(0));
    }

    [Test]
    public async Task RunAsync_WhenMixedFilesExist_SkipsPgpFilesAndEncryptsRest()
    {
        // Arrange
        var blobNames = new[] { "file.txt", "already.pgp", "data.csv" };
        _mockBlobStorageService
            .Setup(s => s.ListBlobNamesAsync(EncryptFunction.InboxContainer, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(blobNames);

        _mockBlobStorageService
            .Setup(s => s.DownloadBlobAsync(EncryptFunction.InboxContainer, It.IsNotIn("already.pgp"), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new byte[] { 5 });

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act
        var response = await _sut.RunAsync(request, CancellationToken.None);

        // Assert
        var json = await ReadResponseJsonAsync(response);
        Assert.That(json.GetProperty("encrypted").GetInt32(), Is.EqualTo(2));
        Assert.That(json.GetProperty("skipped").GetInt32(), Is.EqualTo(1));
    }

    [Test]
    public async Task RunAsync_WhenFileEncrypted_OutputBlobNameHasPgpExtension()
    {
        // Arrange
        _mockBlobStorageService
            .Setup(s => s.ListBlobNamesAsync(EncryptFunction.InboxContainer, It.IsAny<string?>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new[] { "document.txt" });

        _mockBlobStorageService
            .Setup(s => s.DownloadBlobAsync(EncryptFunction.InboxContainer, "document.txt", It.IsAny<CancellationToken>()))
            .ReturnsAsync(new byte[] { 9 });

        var request = new TestHttpRequestData(_mockFunctionContext.Object);

        // Act
        await _sut.RunAsync(request, CancellationToken.None);

        // Assert — output blob must be "document.txt.pgp"
        _mockBlobStorageService.Verify(
            s => s.UploadBlobAsync(
                EncryptFunction.OutboxContainer,
                "document.txt.pgp",
                EncryptedBytes,
                "application/pgp-encrypted",
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    private static async Task<JsonElement> ReadResponseJsonAsync(HttpResponseData response)
    {
        response.Body.Seek(0, SeekOrigin.Begin);
        return await JsonSerializer.DeserializeAsync<JsonElement>(response.Body);
    }
}
