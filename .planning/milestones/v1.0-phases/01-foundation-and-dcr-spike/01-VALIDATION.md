---
phase: 1
slug: foundation-and-dcr-spike
status: draft
nyquist_compliant: false
wave_0_complete: false
created: 2026-03-20
---

# Phase 1 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit (McpAuth.Tests) + `dotnet build` + `dotnet run` |
| **Config file** | `McpAuth.Tests/McpAuth.Tests.csproj` — Wave 0 creates it |
| **Quick run command** | `dotnet build` |
| **Full suite command** | `dotnet test` |
| **Estimated runtime** | ~15 seconds |

---

## Sampling Rate

- **After every task commit:** Run `dotnet build`
- **After every plan wave:** Run `dotnet test`
- **Before `/gsd:verify-work`:** Full suite must be green
- **Max feedback latency:** 15 seconds

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|-----------|-------------------|-------------|--------|
| 1-01-01 | 01 | 1 | INFRA-01 | build | `dotnet build` | ❌ W0 | ⬜ pending |
| 1-01-02 | 01 | 1 | INFRA-02 | build | `dotnet build` | ❌ W0 | ⬜ pending |
| 1-01-03 | 01 | 1 | INFRA-03 | build | `dotnet build` | ❌ W0 | ⬜ pending |
| 1-02-01 | 02 | 2 | DCR-01 | manual | see Manual-Only | ❌ W0 | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `McpAuth/McpAuth.csproj` — project file targeting netstandard2.0;net9.0
- [ ] `DiceServer/DiceServer.csproj` — project file targeting net9.0
- [ ] `McpAuth.Tests/McpAuth.Tests.csproj` — xUnit project targeting net9.0
- [ ] `MCP-OAuth2.sln` — solution file referencing all three projects

*Wave 0 = the scaffolding plan itself creates these. No pre-existing test files needed.*

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| LogTo returns response to DCR POST | DCR-01 | Network call to external service | Run cURL in `docs/spikes/dcr-logto-spike.md`, capture response, document SÍ/NO decision |
| Spike document exists with conclusion | DCR-01 | Document review | Read `docs/spikes/dcr-logto-spike.md`, verify it ends with explicit "Soporta DCR anónimo: SÍ/NO" |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 15s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
