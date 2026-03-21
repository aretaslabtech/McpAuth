---
phase: 2
slug: discovery-token-validation-di
status: draft
nyquist_compliant: false
wave_0_complete: false
created: 2026-03-21
---

# Phase 2 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit 2.9.2 |
| **Config file** | `tests/McpAuth.Tests/McpAuth.Tests.csproj` |
| **Quick run command** | `dotnet test tests/McpAuth.Tests/ --filter "Category=Phase2" --no-build -v q` |
| **Full suite command** | `dotnet test tests/McpAuth.Tests/ --no-build -v q` |
| **Estimated runtime** | ~10 seconds |

---

## Sampling Rate

- **After every task commit:** Run `dotnet test tests/McpAuth.Tests/ --filter "Category=Phase2" --no-build -v q`
- **After every plan wave:** Run `dotnet test tests/McpAuth.Tests/ --no-build -v q`
- **Before `/gsd:verify-work`:** Full suite must be green
- **Max feedback latency:** 15 seconds

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|-----------|-------------------|-------------|--------|
| 2-W0-01 | 01 | 0 | DI-01, DI-02 | unit | `dotnet test --filter "FullyQualifiedName~DiRegistrationTests"` | ❌ W0 | ⬜ pending |
| 2-W0-02 | 01 | 0 | TOKEN-02, TOKEN-03, TOKEN-04 | unit | `dotnet test --filter "FullyQualifiedName~TokenValidationParametersTests"` | ❌ W0 | ⬜ pending |
| 2-W0-03 | 01 | 0 | DISC-01, DISC-02 | integration | `dotnet test --filter "FullyQualifiedName~ProtectedResourceMetadataTests"` | ❌ W0 | ⬜ pending |
| 2-W0-04 | 01 | 0 | infra | integration | `dotnet test tests/McpAuth.Tests/ --no-build -v q` | ❌ W0 | ⬜ pending |
| 2-01-01 | 01 | 1 | DI-01, DI-02 | unit | `dotnet test --filter "FullyQualifiedName~DiRegistrationTests"` | ✅ W0 | ⬜ pending |
| 2-01-02 | 01 | 1 | TOKEN-01, TOKEN-02, TOKEN-03, TOKEN-04 | unit | `dotnet test --filter "FullyQualifiedName~TokenValidationParametersTests"` | ✅ W0 | ⬜ pending |
| 2-01-03 | 01 | 1 | DISC-03 | integration | `dotnet test --filter "FullyQualifiedName~OidcDiscoveryTests"` | ❌ W0 | ⬜ pending |
| 2-02-01 | 02 | 2 | DISC-01, DISC-02, DI-03 | integration | `dotnet test --filter "FullyQualifiedName~ProtectedResourceMetadataTests"` | ✅ W0 | ⬜ pending |
| 2-02-02 | 02 | 2 | TOKEN-05 | integration | `dotnet test --filter "FullyQualifiedName~JwksCacheTests"` | ❌ W0 | ⬜ pending |
| 2-02-03 | 02 | 2 | DI-03 | integration | `dotnet test --filter "FullyQualifiedName~MiddlewarePipelineTests"` | ❌ W0 | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `tests/McpAuth.Tests/DiRegistrationTests.cs` — stubs for DI-01, DI-02
- [ ] `tests/McpAuth.Tests/TokenValidationParametersTests.cs` — stubs for TOKEN-02, TOKEN-03, TOKEN-04
- [ ] `tests/McpAuth.Tests/ProtectedResourceMetadataTests.cs` — stubs for DISC-01, DISC-02
- [ ] `tests/McpAuth.Tests/IntegrationTestBase.cs` — shared `WebApplicationFactory` setup
- [ ] Add NuGet reference: `Microsoft.AspNetCore.Mvc.Testing` to `tests/McpAuth.Tests/McpAuth.Tests.csproj`

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| Keycloak audience mapper adds `aud` to tokens | TOKEN-02, TOKEN-03 | Requires live Keycloak realm provisioning | 1. Run provisioning script. 2. Obtain token via DCR. 3. Decode JWT. 4. Verify `aud` claim equals `client_id`. |
| Server starts with Keycloak unreachable | D-17 | Requires Keycloak to be stopped | 1. Stop Keycloak. 2. `dotnet run` DiceServer. 3. Verify server is listening. 4. Hit protected endpoint — expect 401 (not 500). |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 15s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
