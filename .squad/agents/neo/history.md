# Neo — History

## 2026-06-08 — Team Hired

- Joined team as Backend Engineer for AISDevWithGitHubSquad project
- **Project:** Azure Function App (.NET 9 Isolated Worker) with PGP key generation, file encryption, and file decryption
- **Owner:** Cameron McKay
- **Stack:** .NET 9 C#, Azure Functions v4 Isolated Worker, Azure.Storage.Blobs, BouncyCastle.Cryptography, NUnit
- **Endpoints to build:**
  - POST `/api/generate-keys` — PGP key pair → `keys` container
  - POST `/api/encrypt` — plaintext from `encryptinbox` → PGP encrypted to `encryptedoutbox`
  - POST `/api/decrypt` — `.pgp` files from `decryptinbox` → plaintext to `decryptoutbox`
- Responsible for all C# implementation; must use DI and interfaces for testability

## 2026-06-08 — PgpCore Implementation
Built Azure Function App from scratch using PgpCore (not BouncyCastle). Key learnings:
- PgpCore 5.7.0 GenerateKeyAsync only has file-path overload — used temp files with try/finally cleanup
- EncryptionKeys constructor: public key only for encryption; private key + passphrase for decryption
- All services sealed, all public APIs XML-documented, file-scoped namespaces, C# 14
- Build: 0 errors
