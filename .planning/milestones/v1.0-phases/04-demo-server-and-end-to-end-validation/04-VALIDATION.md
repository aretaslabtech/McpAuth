---
phase: 4
slug: demo-server-and-end-to-end-validation
status: draft
nyquist_compliant: false
wave_0_complete: false
created: 2026-03-22
---

# Phase 4 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit (existing in McpAuth.Tests) |
| **Config file** | `tests/McpAuth.Tests/McpAuth.Tests.csproj` |
| **Quick run command** | `dotnet test tests/McpAuth.Tests --filter "Category=Unit" --no-build` |
| **Full suite command** | `dotnet test tests/McpAuth.Tests --no-build` |
| **Estimated runtime** | ~10 seconds |

---

## Sampling Rate

- **After every task commit:** Run `dotnet test tests/McpAuth.Tests --filter "Category=Unit" --no-build`
- **After every plan wave:** Run `dotnet test tests/McpAuth.Tests --no-build`
- **Before `/gsd:verify-work`:** Full suite must be green
- **Max feedback latency:** 15 seconds

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|-----------|-------------------|-------------|--------|
| 4-01-01 | 01 | 1 | DEMO-01 | unit | `dotnet test --filter "DiceTools"` | ❌ W0 | ⬜ pending |
| 4-01-02 | 01 | 1 | DEMO-02 | unit | `dotnet test --filter "DiceTools"` | ❌ W0 | ⬜ pending |
| 4-01-03 | 01 | 1 | DEMO-03 | integration | `dotnet test --filter "DiceServer"` | ❌ W0 | ⬜ pending |
| 4-01-04 | 01 | 2 | DEMO-04 | manual | see Manual-Only Verifications | n/a | ⬜ pending |
| 4-01-05 | 01 | 2 | DEMO-05 | manual | see Manual-Only Verifications | n/a | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `tests/McpAuth.Tests/DiceTools/DiceToolsTests.cs` — unit tests for `roll_d6` and `roll_xdy`
- [ ] `tests/McpAuth.Tests/DiceTools/DiceServerIntegrationTests.cs` — integration test for server startup and public tool access

*Existing test infrastructure (xUnit) covers the framework requirements.*

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Full OAuth2 E2E flow with real MCP client | DEMO-04 | Requires live Keycloak + MCP client; not automatable in CI | Run E2E curl script: DCR → auth → token → `roll_xdy` call. Verify dice results returned. |
| `roll_xdy` rejects unauthenticated calls | DEMO-05 | Integration with live Keycloak token validation | Call `roll_xdy` without Bearer token; verify 401 with `WWW-Authenticate: Bearer` header and `resource_metadata` URI. |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 15s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
