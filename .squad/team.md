# Squad Team

> AISDevWithGitHubSquad

## Coordinator

| Name | Role | Notes |
|------|------|-------|
| Squad | Coordinator | Routes work, enforces handoffs and reviewer gates. |

## Members

| Name | Role | Charter | Status |
|------|------|---------|--------|
| Morpheus | Integration Architect | .squad/agents/morpheus/charter.md | 🏗️ Active |
| Neo | Backend Engineer | .squad/agents/neo/charter.md | 🔧 Active |
| Tank | Data Engineer | .squad/agents/tank/charter.md | 📊 Active |
| Dozer | DevOps Engineer | .squad/agents/dozer/charter.md | ⚙️ Active |
| Seraph | Security Engineer | .squad/agents/seraph/charter.md | 🔒 Active |
| Oracle | Business Analyst | .squad/agents/oracle/charter.md | 📝 Active |
| Switch | QA Engineer | .squad/agents/switch/charter.md | 🧪 Active |
| Niobe | Project Manager | .squad/agents/niobe/charter.md | 👤 Active |
| Scribe | Session Logger | .squad/agents/scribe/charter.md | 📋 Always |
| Ralph | Work Monitor | .squad/agents/ralph/charter.md | 🔄 Always |
| Rai | RAI Reviewer | .squad/agents/Rai/charter.md | 🛡️ Always |

## Project Context

- **Project:** AISDevWithGitHubSquad — Azure Function App (.NET 9 Isolated Worker) with PGP encryption/decryption
- **Owner:** Cameron McKay
- **Tech Stack:** .NET 9 C#, Azure Functions v4 Isolated Worker, Azure Blob Storage, PgpCore (PGP), NUnit, GitHub Actions, Bicep
- **Core Features:** PGP key generation (stored in `keys` container), file encryption (`encryptinbox` → `encryptedoutbox`), file decryption (`decryptinbox` → `decryptoutbox`)
- **Created:** 2026-06-08
