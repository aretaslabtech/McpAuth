---
phase: 06
slug: developer-onboarding-and-publishing
status: draft
nyquist_compliant: false
wave_0_complete: false
created: 2026-03-23
---

# Phase 06 — Validation Strategy

> Per-phase validation contract for feedback sampling during execution.

---

## Test Infrastructure

| Property | Value |
|----------|-------|
| **Framework** | xUnit (existente en McpAuth.Tests) + bash assertions en scripts |
| **Config file** | `tests/McpAuth.Tests/McpAuth.Tests.csproj` |
| **Quick run command** | `dotnet test tests/McpAuth.Tests --no-build -q` |
| **Full suite command** | `dotnet build && dotnet test tests/McpAuth.Tests -q` |
| **Estimated runtime** | ~10 segundos |

---

## Sampling Rate

- **After every task commit:** Run `dotnet test tests/McpAuth.Tests --no-build -q`
- **After every plan wave:** Run `dotnet build && dotnet test tests/McpAuth.Tests -q`
- **Before `/gsd:verify-work`:** Full suite must be green
- **Max feedback latency:** 15 segundos

---

## Per-Task Verification Map

| Task ID | Plan | Wave | Requirement | Test Type | Automated Command | File Exists | Status |
|---------|------|------|-------------|-----------|-------------------|-------------|--------|
| 06-01-01 | 01 | 1 | DOC-02 | manual | `grep -c '## ' README.md` | ❌ W0 | ⬜ pending |
| 06-01-02 | 01 | 1 | DOC-02 | manual | `grep 'AddMcpOAuth2' README.md` | ❌ W0 | ⬜ pending |
| 06-02-01 | 02 | 1 | DOC-03 | manual | `grep -c '## ' docs/usage.md` | ❌ W0 | ⬜ pending |
| 06-02-02 | 02 | 1 | DOC-03 | manual | `grep 'ClockSkew\|JwksCacheInterval' docs/usage.md` | ❌ W0 | ⬜ pending |
| 06-03-01 | 03 | 2 | KC-01 | bash | `bash -n scripts/keycloak-create-realm.sh` | ❌ W0 | ⬜ pending |
| 06-03-02 | 03 | 2 | KC-02 | bash | `grep 'KC_REALM\|KC_AUDIENCE\|KC_SCOPE' scripts/keycloak-create-realm.sh` | ❌ W0 | ⬜ pending |
| 06-04-01 | 04 | 2 | PKG-03 | bash | `bash -n scripts/publish-nuget.sh` | ❌ W0 | ⬜ pending |
| 06-04-02 | 04 | 2 | PKG-03 | bash | `grep 'dotnet build\|dotnet test\|dotnet pack\|nuget push' scripts/publish-nuget.sh` | ❌ W0 | ⬜ pending |
| 06-04-03 | 04 | 2 | PKG-04 | manual | `grep 'dotnet nuget add source' docs/usage.md` | ❌ W0 | ⬜ pending |

*Status: ⬜ pending · ✅ green · ❌ red · ⚠️ flaky*

---

## Wave 0 Requirements

- [ ] `README.md` — archivo no existe aún, debe crearse en Wave 1
- [ ] `docs/usage.md` — directorio `docs/` y archivo no existen aún, debe crearse en Wave 1
- [ ] `scripts/keycloak-create-realm.sh` — archivo no existe aún, debe crearse en Wave 2
- [ ] `scripts/publish-nuget.sh` — archivo no existe aún, debe crearse en Wave 2
- [ ] `.env.example` — archivo no existe aún, debe crearse con publish script
- [ ] `.gitignore` debe incluir `.env` (raíz) antes de crear `.env.example`

*Los entregables de esta fase son archivos nuevos — Wave 0 es la creación de estos archivos con contenido completo, no stubs.*

---

## Manual-Only Verifications

| Behavior | Requirement | Why Manual | Test Instructions |
|----------|-------------|------------|-------------------|
| README quickstart funciona end-to-end | DOC-02 | Requiere Keycloak real + DiceServer corriendo | Seguir el README paso a paso en entorno limpio |
| `docs/usage.md` troubleshooting es correcto | DOC-03 | Los errores descritos deben coincidir con errores reales del servidor | Reproducir manualmente un 401 y un scope error, comparar con docs |
| `keycloak-create-realm.sh` idempotencia real | KC-02 | Requiere Keycloak real en auth.aretaslab.tech | Ejecutar el script dos veces, verificar que el segundo run no falla y no duplica recursos |
| Package instalable desde GitHub Packages | PKG-04 | Requiere publicar el package primero | `dotnet add package Aretaslab.McpAuth --source github` en proyecto de prueba |

---

## Validation Sign-Off

- [ ] All tasks have `<automated>` verify or Wave 0 dependencies
- [ ] Sampling continuity: no 3 consecutive tasks without automated verify
- [ ] Wave 0 covers all MISSING references
- [ ] No watch-mode flags
- [ ] Feedback latency < 15s
- [ ] `nyquist_compliant: true` set in frontmatter

**Approval:** pending
