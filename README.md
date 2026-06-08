# PgpFunctionApp

An Azure Function App (.NET 9 isolated worker) that exposes HTTP endpoints for PGP key generation, file encryption, and file decryption. Files are stored in and read from Azure Blob Storage.

## Solution Structure

```
PgpFunctionApp.sln
├── src/
│   └── PgpFunctionApp/
│       ├── PgpFunctionApp.csproj
│       ├── Program.cs
│       ├── host.json
│       ├── local.settings.json
│       ├── Functions/
│       │   ├── GenerateKeysFunction.cs
│       │   ├── EncryptFunction.cs
│       │   └── DecryptFunction.cs
│       └── Services/
│           ├── IPgpService.cs
│           ├── PgpService.cs
│           ├── IBlobStorageService.cs
│           └── BlobStorageService.cs
└── tests/
    └── PgpFunctionApp.Tests/
        ├── PgpFunctionApp.Tests.csproj
        ├── Helpers/
        │   ├── TestHttpRequestData.cs
        │   ├── TestHttpResponseData.cs
        │   └── FakeAsyncPageable.cs
        ├── Functions/
        │   ├── GenerateKeysFunctionTests.cs
        │   ├── EncryptFunctionTests.cs
        │   └── DecryptFunctionTests.cs
        └── Services/
            ├── PgpServiceTests.cs
            └── BlobStorageServiceTests.cs
```

## HTTP Endpoints

### POST /api/generate-keys

Generates a new PGP key pair and stores the public and private keys in the `keys` blob container.

- **Method:** `POST`
- **Route:** `/api/generate-keys`
- **Request body:** none
- **Configuration used:** `PGP_USERNAME` (optional, defaults to `pgp@example.com`), `PGP_PASSPHRASE` (required)
- **Response:** `200 OK` with JSON body `{ "message": "Keys generated.", "publicKeyBlob": "keys/public.asc", "privateKeyBlob": "keys/private.asc" }`

### POST /api/encrypt

Reads all non-`.pgp` files from the `encryptinbox` container, encrypts each using the public key stored at `keys/public.asc`, and writes the encrypted files to `encryptedoutbox` with a `.pgp` extension appended.

- **Method:** `POST`
- **Route:** `/api/encrypt`
- **Request body:** none
- **Response:** `200 OK` with JSON body `{ "message": "Encryption complete.", "filesEncrypted": <count> }`

### POST /api/decrypt

Reads all `.pgp` files from the `decryptinbox` container, decrypts each using the private key stored at `keys/private.asc` and the configured passphrase, and writes the decrypted files to `decryptoutbox` with the `.pgp` extension stripped.

- **Method:** `POST`
- **Route:** `/api/decrypt`
- **Request body:** none
- **Configuration used:** `PGP_PASSPHRASE` (required)
- **Response:** `200 OK` with JSON body `{ "message": "Decryption complete.", "filesDecrypted": <count> }`

## Services

### IPgpService / PgpService

Wraps [PgpCore](https://github.com/mattosaurus/PgpCore) (v5.7.0, backed by Portable.BouncyCastle) to provide three operations:

| Method | Description |
|--------|-------------|
| `GenerateKeyPairAsync(username, passphrase)` | Generates an RSA-1024 key pair and returns the armored public and private key bytes. Uses temporary files internally because PgpCore 5.7.0 `GenerateKeyAsync` requires file paths. |
| `EncryptAsync(plaintext, publicKey)` | Encrypts a byte array using a PGP public key and returns the armored ciphertext. |
| `DecryptAsync(ciphertext, privateKey, passphrase)` | Decrypts a PGP-encrypted byte array using a private key and passphrase. |

### IBlobStorageService / BlobStorageService

Wraps the Azure Blob Storage SDK v12 (`Azure.Storage.Blobs`) to abstract container and blob operations:

| Method | Description |
|--------|-------------|
| `ListBlobNamesAsync(containerName)` | Returns all blob names in the specified container. |
| `DownloadBlobAsync(containerName, blobName)` | Downloads a blob as a byte array. |
| `UploadBlobAsync(containerName, blobName, data, contentType)` | Creates the container if it does not exist, then uploads or overwrites the blob. |
| `BlobExistsAsync(containerName, blobName)` | Returns `true` if the specified blob exists. |

## Configuration

| Setting | Required | Description | Example |
|---------|----------|-------------|---------|
| `AzureWebJobsStorage` | Yes | Connection string for Azure Storage (keys + inbox/outbox containers). | `UseDevelopmentStorage=true` |
| `FUNCTIONS_WORKER_RUNTIME` | Yes | Must be `dotnet-isolated`. | `dotnet-isolated` |
| `PGP_USERNAME` | No | Identity embedded in the generated PGP key. Defaults to `pgp@example.com`. | `ops@mycompany.com` |
| `PGP_PASSPHRASE` | Yes (for generate-keys and decrypt) | Passphrase protecting the private key. Store securely (Key Vault in production). | `change-me-in-production` |

Local values are set in `src/PgpFunctionApp/local.settings.json` (not committed to source control for production secrets).

## NuGet Dependencies

| Package | Version | Purpose |
|---------|---------|---------|
| `PgpCore` | 5.7.0 | PGP key generation, encryption, and decryption via BouncyCastle. |
| `Portable.BouncyCastle` | 1.8.9 | Cryptographic primitives underlying PgpCore. |
| `Azure.Storage.Blobs` | 12.22.2 | Blob Storage SDK used by `BlobStorageService`. |
| `Microsoft.Azure.Functions.Worker` | 2.0.0 | Isolated worker host for Azure Functions v4. |
| `Microsoft.Azure.Functions.Worker.Extensions.Http` | 3.2.0 | HTTP trigger binding. |
| `Microsoft.ApplicationInsights.WorkerService` | 2.22.0 | Application Insights telemetry. |
| `Microsoft.Azure.Functions.Worker.ApplicationInsights` | 1.2.0 | Application Insights integration for the isolated worker. |

## Running Locally

1. Install [Azure Functions Core Tools v4](https://learn.microsoft.com/en-us/azure/azure-functions/functions-run-local).
2. Install [Azurite](https://learn.microsoft.com/en-us/azure/storage/common/storage-use-azurite) (local Azure Storage emulator) and start it.
3. From the repo root:

```bash
cd src/PgpFunctionApp
func start
```

## Running Tests

The test suite uses NUnit 4 and Moq. There are 26 tests across two suites:

| Suite | Tests | Notes |
|-------|-------|-------|
| `Functions/GenerateKeysFunctionTests` | 4 | Mocks `IPgpService`, `IBlobStorageService`, `IConfiguration` |
| `Functions/EncryptFunctionTests` | 4 | Mocks `IPgpService`, `IBlobStorageService` |
| `Functions/DecryptFunctionTests` | 5 | Mocks `IPgpService`, `IBlobStorageService`, `IConfiguration` |
| `Services/PgpServiceTests` | 7 | Real PgpCore operations — no mocking |
| `Services/BlobStorageServiceTests` | 6 | Mocks Azure SDK `BlobServiceClient` / `BlobContainerClient` / `BlobClient` |

**Run tests:**

```bash
dotnet test tests/PgpFunctionApp.Tests/PgpFunctionApp.Tests.csproj
```

**Run with code coverage:**

```bash
dotnet test tests/PgpFunctionApp.Tests/PgpFunctionApp.Tests.csproj --collect:"XPlat Code Coverage"
```

Coverage note: all hand-written production classes (`Functions/`, `Services/`) achieve 100% line and branch coverage. The overall project rate is lower because coverlet also instruments Azure Functions SDK auto-generated classes (`DirectFunctionExecutor`, `GeneratedFunctionMetadataProvider`, etc.) which are not exercisable via unit tests.

### Test Infrastructure Helpers

| File | Purpose |
|------|---------|
| `Helpers/TestHttpRequestData.cs` | Concrete `HttpRequestData` stub for the isolated worker model. |
| `Helpers/TestHttpResponseData.cs` | Concrete `HttpResponseData` stub with in-memory body stream. |
| `Helpers/FakeAsyncPageable.cs` | In-memory `AsyncPageable<T>` implementation for mocking `GetBlobsAsync`. |
