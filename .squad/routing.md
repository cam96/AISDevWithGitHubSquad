# Work Routing

How to decide who handles what.

## Routing Table

| Work Type | Route To | Examples |
|-----------|----------|----------|
| Integration architecture, Azure service selection | Morpheus | Which Azure services to use, event-driven patterns, APIM, naming standards |
| Azure Functions C#, API logic, PGP encryption code | Neo | HTTP triggers, isolated worker model, BouncyCastle, business logic |
| Storage containers, data flows, ingestion/output | Tank | Blob storage operations, container management, file format handling |
| CI/CD pipelines, Bicep IaC, environment provisioning | Dozer | GitHub Actions workflows, Bicep templates, deployment automation |
| Managed Identity, Key Vault, RBAC, network security | Seraph | Security review, auth, secrets management, access policies |
| Requirements, acceptance criteria, integration contracts | Oracle | Business rules, source→target mapping, stakeholder docs |
| Unit tests, NUnit, code coverage, integration testing | Switch | NUnit test projects, 100% coverage, edge cases, regression suites |
| Sprint planning, risk, stakeholder communication | Niobe | Project timelines, status updates, blockers, scope decisions |
| Code review | Morpheus | Architecture review; Neo handles code-level PR review |
| Scope & priorities | Morpheus + Niobe | Architecture trade-offs (Morpheus), timeline/priority (Niobe) |
| Session logging | Scribe | Automatic — never needs routing |
| RAI review | Rai | Content safety, bias checks, credential detection, ethical review |

## Issue Routing

| Label | Action | Who |
|-------|--------|-----|
| `squad` | Triage: analyze issue, assign `squad:{member}` label | Lead |
| `squad:{name}` | Pick up issue and complete the work | Named member |

### How Issue Assignment Works

1. When a GitHub issue gets the `squad` label, the **Lead** triages it — analyzing content, assigning the right `squad:{member}` label, and commenting with triage notes.
2. When a `squad:{member}` label is applied, that member picks up the issue in their next session.
3. Members can reassign by removing their label and adding another member's label.
4. The `squad` label is the "inbox" — untriaged issues waiting for Lead review.

## Rules

1. **Eager by default** — spawn all agents who could usefully start work, including anticipatory downstream work.
2. **Scribe always runs** after substantial work, always as `mode: "background"`. Never blocks.
3. **Quick facts → coordinator answers directly.** Don't spawn an agent for "what port does the server run on?"
4. **When two agents could handle it**, pick the one whose domain is the primary concern.
5. **"Team, ..." → fan-out.** Spawn all relevant agents in parallel as `mode: "background"`.
6. **Anticipate downstream work.** If a feature is being built, spawn the tester to write test cases from requirements simultaneously.
7. **Issue-labeled work** — when a `squad:{member}` label is applied to an issue, route to that member. The Lead handles all `squad` (base label) triage.
