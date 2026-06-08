# Squad Decisions

## Active Decisions

### 2026-06-08: PGP Library — PgpCore over BouncyCastle
**By:** Cameron McKay  
**Decision:** Use `PgpCore` (NuGet) for all PGP operations instead of raw BouncyCastle.  
**Rationale:** Cleaner stream-based API, simpler constructor patterns for key/encrypt/decrypt, reduces boilerplate.

## Governance

- All meaningful changes require team consensus
- Document architectural decisions here
- Keep history focused on work, decisions focused on direction
