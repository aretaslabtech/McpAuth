---
phase: 04-demo-server-and-end-to-end-validation
plan: 02
status: complete
completed: 2026-03-23
---

## Summary

Keycloak scope setup and E2E validation scripts created and verified against live Keycloak and DiceServer.

**One-liner:** Keycloak dice:roll scope + audience mapper configured; E2E validated with 5/5 checks passing against auth.aretaslab.tech and local DiceServer.

## What Was Built

- `scripts/keycloak-setup-dice-scope.sh` — idempotent script that creates the `dice:roll` client scope in realm `mcp-dice`, makes it a realm default, and adds an `oidc-audience-mapper` so tokens carry `aud=dice-server`
- `scripts/e2e-validate.sh` — validates the full OAuth2 flow: DCR → token → public tool (no auth) → protected tool (auth error) → protected tool (valid token) → PRM metadata

## E2E Results (verified 2026-03-23)

| Check | Result |
|-------|--------|
| Token contains dice:roll scope | ✓ PASS |
| roll_d6 without auth returns result | ✓ PASS |
| roll_xd_y without auth returns auth error | ✓ PASS |
| roll_xd_y with valid token returns dice results | ✓ PASS |
| PRM advertises dice:roll scope | ✓ PASS |

## Issues Encountered and Resolved

1. **Stale DiceServer binary** — Port 3000 was occupied by a March 22 build. Killed and relaunched with current code.
2. **Missing `aud` claim** — Keycloak client credentials tokens don't include `aud` by default. JWT Bearer validator rejected all tokens. Fixed by adding an `oidc-audience-mapper` (`aud=dice-server`) to the `dice:roll` scope.
3. **MCP session user consistency** — The SDK enforces that the authenticated user must be consistent throughout a session. An anonymous session (initialized without token) cannot receive authenticated tool calls. Fixed by opening a second session initialized with the Bearer token for the authenticated test.
4. **False positive in step 6 check** — Original script checked for `"result"` in JSON, which exists even in error responses. Fixed to also verify `"isError":true` is absent.

## Key Files

- `scripts/keycloak-setup-dice-scope.sh` — Keycloak provisioning (idempotent)
- `scripts/e2e-validate.sh` — Full OAuth2 E2E validation

## Commits

- `172ae4e` feat(04-02): add Keycloak scope setup and E2E validation scripts
- `097684c` fix(04-02): fix e2e script — snake_case tool names, session ID, notifications/initialized
- `2de9f44` fix(04-02): fix e2e script — two sessions (anon + auth) and audience mapper
- `c792a63` fix(04-02): add audience mapper step to keycloak-setup script
