---
phase: 5
slug: api-documentation-and-package-build
status: draft
nyquist_compliant: false
wave_0_complete: false
created: 2026-03-23
---

# Phase 5 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit (.NET 9) |
| **Config file** | `tests/McpAuth.Tests/McpAuth.Tests.csproj` |
| **Quick run command** | `dotnet test tests/McpAuth.Tests` |
| **Full suite command** | `dotnet build && dotnet test tests/McpAuth.Tests && dotnet pack src/McpAuth -o /tmp/nupkg-test` |
| **Estimated runtime** | ~10 seconds |

---

## Sampling Rate

- **After every task commit:** Run `dotnet build src/McpAuth`
- **After every plan wave:** Run `dotnet build && dotnet test tests/McpAuth.Tests && dotnet pack src/McpAuth -o /tmp/nupkg-test`
- **Before `/gsd:verify-work`:** Full suite must be green
- **Max feedback latency:** 15 seconds

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|-----------|-------------------|-------------|--------|
| 05-01-01 | 01 | 1 | DOC-01 | build | `dotnet build src/McpAuth -warnaserror:CS1591` | ✅ | ⬜ pending |
| 05-01-02 | 01 | 1 | DOC-01 | build | `dotnet build src/McpAuth -warnaserror:CS1591` | ✅ | ⬜ pending |
| 05-02-01 | 02 | 2 | PKG-01 | pack | `dotnet pack src/McpAuth -o /tmp/nupkg-test && ls /tmp/nupkg-test/*.nupkg` | ✅ | ⬜ pending |
| 05-02-02 | 02 | 2 | PKG-02 | inspect | `unzip -p /tmp/nupkg-test/*.nupkg '*.nuspec' \| grep -E 'id\|version\|description\|licenseUrl\|repositoryUrl'` | ✅ | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `WarningsAsErrors` for CS1591 set in `src/McpAuth/McpAuth.csproj` — enables build-time enforcement of XML docs

*If none: "Existing infrastructure covers all phase requirements."*

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| IntelliSense tooltips visible in IDE | DOC-01 | Requires IDE integration, cannot automate | Open project in VS/Rider, hover over public McpAuth types, verify doc tooltips appear |
| .nupkg contains XML docs file | PKG-01 | File listing check | `unzip -l *.nupkg \| grep -E '\.xml$'` |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 15s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
