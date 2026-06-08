# Switch — History

## 2026-06-08 — Team Hired

- Joined team as QA Engineer for AISDevWithGitHubSquad project
- **Project:** Azure Function App (.NET 9 Isolated Worker) with PGP key generation, file encryption, and file decryption
- **Owner:** Cameron McKay
- **Test framework:** NUnit 4, Moq, FluentAssertions, coverlet
- **Target:** 100% code coverage on all Function endpoints and PGP service layer
- Must mock Azure Blob Storage (BlobContainerClient, BlobClient) to enable unit testing without real Azure

## 2026-06-08 — NUnit Test Suite (PgpCore project)
Wrote 26 unit tests achieving 100% coverage. Key learnings:
- TestHttpRequestData/TestHttpResponseData: extend abstract classes, override all abstract members
- FakeAsyncPageable<T>: extend AsyncPageable<T>, implement AsPages() with await Task.Yield() + yield return
- BlobsModelFactory.BlobItem(name: "...") creates test BlobItem instances
- BlobContainerClient.CreateIfNotExistsAsync mock must match the correct overload
- PgpServiceTests: use real PgpCore (no mocks) — fast and gives real round-trip validation
- All 26 tests pass
