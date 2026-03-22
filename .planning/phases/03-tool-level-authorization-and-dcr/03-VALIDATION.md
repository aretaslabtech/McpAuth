---
phase: 03
slug: tool-level-authorization-and-dcr
status: draft
nyquist_compliant: false
wave_0_complete: false
created: 2026-03-22
---

# Phase 03 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit 2.9.2 |
| **Config file** | `tests/McpAuth.Tests/McpAuth.Tests.csproj` |
| **Quick run command** | `dotnet test tests/McpAuth.Tests --filter "Category!=Integration" -v q` |
| **Full suite command** | `dotnet test tests/McpAuth.Tests -v q` |
| **Estimated runtime** | ~15 seconds |

---

## Sampling Rate

- **After every task commit:** Run `dotnet test tests/McpAuth.Tests -v q`
- **After every plan wave:** Run `dotnet test tests/McpAuth.Tests -v q`
- **Before `/gsd:verify-work`:** Full suite must be green
- **Max feedback latency:** ~15 seconds

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|-----------|-------------------|-------------|--------|
| 03-01-01 | 01 | 0 | AUTH-01,AUTH-02,AUTH-04,AUTH-05 | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~McpAuthorizeFilter" -x -v q` | ❌ W0 | ⬜ pending |
| 03-01-02 | 01 | 0 | AUTH-06 | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~McpAuthContext" -x -v q` | ❌ W0 | ⬜ pending |
| 03-01-03 | 01 | 0 | AUTH-03 | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~MixedToolAuth" -x -v q` | ❌ W0 | ⬜ pending |
| 03-02-01 | 02 | 0 | DCR-02 | integration | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~DcrAutoRegister" -x -v q` | ❌ W0 | ⬜ pending |
| 03-02-02 | 02 | 0 | DCR-03,DCR-04 | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~DcrPersistence" -x -v q` | ❌ W0 | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `tests/McpAuth.Tests/Authorization/McpAuthorizeFilterTests.cs` — stubs for AUTH-01, AUTH-02, AUTH-04, AUTH-05
- [ ] `tests/McpAuth.Tests/Authorization/McpAuthContextTests.cs` — stubs para AUTH-06, D-05, D-07, D-08
- [ ] `tests/McpAuth.Tests/Authorization/MixedToolAuthTests.cs` — stubs para AUTH-03
- [ ] `tests/McpAuth.Tests/Dcr/DcrClientTests.cs` — stubs para DCR-02
- [ ] `tests/McpAuth.Tests/Dcr/DcrPersistenceTests.cs` — stubs para DCR-03, DCR-04

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| DCR auto-registration at startup against real Keycloak | DCR-02 | Requiere Keycloak live en `auth.aretaslab.tech` | Arrancar DiceServer sin `Audience` configurado, verificar log "DCR registration successful" y que `mcp-auth-client.json` se crea con `client_id` |
| WWW-Authenticate header en respuesta 401 | AUTH-05 | Requiere cliente HTTP real | `curl -v http://localhost:3000/mcp` sin token, verificar header `WWW-Authenticate: Bearer resource_metadata=` en respuesta |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 15s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
