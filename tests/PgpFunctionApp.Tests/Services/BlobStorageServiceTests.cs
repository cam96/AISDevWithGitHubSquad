using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using Moq;
using NUnit.Framework;
using PgpFunctionApp.Services;
using PgpFunctionApp.Tests.Helpers;
using System.Text;

namespace PgpFunctionApp.Tests.Services;

/// <summary>Unit tests for <see cref="BlobStorageService"/>.</summary>
[TestFixture]
[Category("Unit")]
public sealed class BlobStorageServiceTests
{
    private Mock<BlobServiceClient> _mockBlobServiceClient = null!;
    private Mock<BlobContainerClient> _mockContainerClient = null!;
    private Mock<BlobClient> _mockBlobClient = null!;
    private BlobStorageService _sut = null!;

    private const string ContainerName = "test-container";
    private const string BlobName = "test.txt";

    [SetUp]
    public void SetUp()
    {
        _mockBlobServiceClient = new Mock<BlobServiceClient>();
        _mockContainerClient = new Mock<BlobContainerClient>();
        _mockBlobClient = new Mock<BlobClient>();

        _mockBlobServiceClient
            .Setup(c => c.GetBlobContainerClient(ContainerName))
            .Returns(_mockContainerClient.Object);

        _mockContainerClient
            .Setup(c => c.GetBlobClient(BlobName))
            .Returns(_mockBlobClient.Object);

        _sut = new BlobStorageService(_mockBlobServiceClient.Object);
    }

    [Test]
    public async Task ListBlobNamesAsync_WhenBlobsExist_ReturnsAllNames()
    {
        // Arrange
        var blobItems = new[]
        {
            BlobsModelFactory.BlobItem(name: "file1.txt"),
            BlobsModelFactory.BlobItem(name: "file2.txt")
        };

        _mockContainerClient
            .Setup(c => c.GetBlobsAsync(
                It.IsAny<BlobTraits>(),
                It.IsAny<BlobStates>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new FakeAsyncPageable<BlobItem>(blobItems));

        // Act
        var result = await _sut.ListBlobNamesAsync(ContainerName);

        // Assert
        Assert.That(result, Is.EquivalentTo(new[] { "file1.txt", "file2.txt" }));
    }

    [Test]
    public async Task ListBlobNamesAsync_WhenNoBlobsExist_ReturnsEmptyList()
    {
        // Arrange
        _mockContainerClient
            .Setup(c => c.GetBlobsAsync(
                It.IsAny<BlobTraits>(),
                It.IsAny<BlobStates>(),
                It.IsAny<string?>(),
                It.IsAny<CancellationToken>()))
            .Returns(new FakeAsyncPageable<BlobItem>(Array.Empty<BlobItem>()));

        // Act
        var result = await _sut.ListBlobNamesAsync(ContainerName);

        // Assert
        Assert.That(result, Is.Empty);
    }

    [Test]
    public async Task DownloadBlobAsync_WhenBlobExists_ReturnsContent()
    {
        // Arrange
        var content = Encoding.UTF8.GetBytes("hello world");

        _mockBlobClient
            .Setup(b => b.DownloadToAsync(It.IsAny<Stream>(), It.IsAny<CancellationToken>()))
            .Callback<Stream, CancellationToken>((stream, _) =>
            {
                stream.Write(content);
            })
            .ReturnsAsync(Mock.Of<Response>());

        // Act
        var result = await _sut.DownloadBlobAsync(ContainerName, BlobName);

        // Assert
        Assert.That(result, Is.EqualTo(content));
    }

    [Test]
    public async Task UploadBlobAsync_WhenCalled_CreatesContainerAndUploadsBlob()
    {
        // Arrange
        var content = new byte[] { 1, 2, 3 };
        const string contentType = "text/plain";

        // Production code calls CreateIfNotExistsAsync(cancellationToken: ct) which resolves
        // to the full overload with default values for publicAccessType, metadata, encryptionScopeOptions.
        _mockContainerClient
            .Setup(c => c.CreateIfNotExistsAsync(
                It.IsAny<PublicAccessType>(),
                It.IsAny<IDictionary<string, string>?>(),
                It.IsAny<BlobContainerEncryptionScopeOptions?>(),
                It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Response<BlobContainerInfo>>());

        _mockBlobClient
            .Setup(b => b.UploadAsync(It.IsAny<Stream>(), It.IsAny<BlobUploadOptions>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(Mock.Of<Response<BlobContentInfo>>());

        // Act
        await _sut.UploadBlobAsync(ContainerName, BlobName, content, contentType);

        // Assert
        _mockBlobClient.Verify(
            b => b.UploadAsync(
                It.IsAny<Stream>(),
                It.Is<BlobUploadOptions>(o => o.HttpHeaders!.ContentType == contentType),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Test]
    public async Task BlobExistsAsync_WhenBlobExists_ReturnsTrue()
    {
        // Arrange
        _mockBlobClient
            .Setup(b => b.ExistsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Response.FromValue(true, Mock.Of<Response>()));

        // Act
        var result = await _sut.BlobExistsAsync(ContainerName, BlobName);

        // Assert
        Assert.That(result, Is.True);
    }

    [Test]
    public async Task BlobExistsAsync_WhenBlobDoesNotExist_ReturnsFalse()
    {
        // Arrange
        _mockBlobClient
            .Setup(b => b.ExistsAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Response.FromValue(false, Mock.Of<Response>()));

        // Act
        var result = await _sut.BlobExistsAsync(ContainerName, BlobName);

        // Assert
        Assert.That(result, Is.False);
    }
}
