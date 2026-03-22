# Roadmap: MCP OAuth2 Library para C#

## Overview

This roadmap delivers a reusable C# library that abstracts MCP OAuth2 authentication, validated by a dice-rolling demo server. The journey starts with project scaffolding and a critical DCR spike (Phase 1), builds the library's core token validation and metadata discovery (Phase 2), adds per-tool authorization enforcement (Phase 3), and proves everything works end-to-end with the demo server (Phase 4). Each phase delivers a verifiable, coherent capability that the next phase builds upon.

## Phases

**Phase Numbering:**
- Integer phases (1, 2, 3): Planned milestone work
- Decimal phases (2.1, 2.2): Urgent insertions (marked with INSERTED)

Decimal phases appear between their surrounding integers in numeric order.

- [ ] **Phase 1: Foundation and DCR Spike** - Project skeleton, .NET 9 setup, MCP SDK wiring, and DCR feasibility spike against LogTo
- [x] **Phase 01.1: Provisionar Keycloak + Cloudflare Tunnel para auth.aretaslab.tech** (INSERTED) - Deploy Keycloak on VPS, expose via Cloudflare Tunnel, create mcp-dice realm with anonymous DCR (completed 2026-03-21)
- [ ] **Phase 2: Discovery, Token Validation, and DI** - Metadata endpoints, JWT validation with JWKS caching, and the library's public DI surface
- [ ] **Phase 3: Tool-Level Authorization and DCR Implementation** - McpAuthorize attribute, scope enforcement, auth context, and DCR flow based on spike results
- [ ] **Phase 4: Demo Server and End-to-End Validation** - Complete dice server with public and protected tools, full OAuth2 flow validated with a real MCP client

## Phase Details

### Phase 1: Foundation and DCR Spike
**Goal**: A compilable solution with library and demo projects wired to the MCP SDK, plus a resolved answer on LogTo DCR support
**Depends on**: Nothing (first phase)
**Requirements**: INFRA-01, INFRA-02, INFRA-03, DCR-01
**Success Criteria** (what must be TRUE):
  1. The solution opens, builds, and runs with two projects: McpAuth library and DiceServer demo
  2. Both projects target .NET 9 and reference the MCP SDK NuGet packages (prerelease)
  3. A spike document exists confirming whether LogTo supports anonymous DCR (RFC 7591) with evidence from a real request to the LogTo instance
  4. If DCR is not supported anonymously, a documented alternative strategy exists (Management API or manual registration)
**Plans**: 2 plans

Plans:
- [x] 01-01-PLAN.md — Scaffold .NET 9 solution with McpAuth, DiceServer, and McpAuth.Tests projects wired to MCP SDK
- [ ] 01-02-PLAN.md — Execute DCR spike against LogTo and document anonymous DCR support with real HTTP evidence

### Phase 01.1: Provisionar Keycloak + Cloudflare Tunnel para auth.aretaslab.tech (INSERTED)

**Goal:** Keycloak running on VPS, exposed at auth.aretaslab.tech via Cloudflare Tunnel, with realm mcp-dice created and anonymous DCR (RFC 7591) enabled
**Requirements**: KC-01, KC-02, KC-03
**Depends on:** Phase 1
**Success Criteria** (what must be TRUE):
  1. `curl https://auth.aretaslab.tech/realms/mcp-dice/.well-known/openid-configuration | jq .registration_endpoint` returns a URL (not null)
  2. Anonymous DCR POST to the registration_endpoint returns HTTP 201
  3. Data persists after `docker compose restart`
**Plans:** 2/2 plans complete

Plans:
- [x] 01.1-01-PLAN.md — Create docker-compose.yml, .env.example, .gitignore update, and provisioning runbook
- [x] 01.1-02-PLAN.md — Deploy on VPS, configure Cloudflare Tunnel, provision mcp-dice realm, verify acceptance criteria

### Phase 2: Discovery, Token Validation, and DI
**Goal**: The McpAuth library validates JWT tokens from Keycloak, exposes the OAuth2 Protected Resource Metadata endpoint, auto-discovers Authorization Server metadata, and provides a clean DI surface via AddMcpOAuth2() and MapMcpOAuth2Metadata()
**Depends on**: Phase 1
**Requirements**: DISC-01, DISC-02, DISC-03, TOKEN-01, TOKEN-02, TOKEN-03, TOKEN-04, TOKEN-05, DI-01, DI-02, DI-03
**Success Criteria** (what must be TRUE):
  1. A GET request to `/.well-known/oauth-protected-resource` returns valid JSON with the authorization_server URL pointing to Keycloak
  2. The library automatically discovers Authorization Server metadata (token endpoint, JWKS URI, etc.) from the configured Keycloak URL without hardcoded endpoints
  3. A request with a valid JWT from Keycloak passes validation; a request with an expired, wrong-issuer, wrong-audience, or tampered token is rejected
  4. JWKS keys are cached and the library handles key rotation without restart
  5. A developer can configure the library with a single `AddMcpOAuth2(options => ...)` call specifying only the AuthServerUrl and Audience as minimum configuration
**Plans**: 2 plans

Plans:
- [x] 02-01-PLAN.md — Core DI surface: McpAuthOptions, IMcpOAuth2Builder, AddMcpOAuth2() with JWT Bearer + MCP auth, unit tests
- [x] 02-02-PLAN.md — MapMcpOAuth2Metadata(), DiceServer wiring, integration tests for PRM endpoint and JWKS cache

### Phase 3: Tool-Level Authorization and DCR Implementation
**Goal**: Individual MCP tools can be marked as protected with an attribute, and the library enforces token and scope requirements at tool dispatch time, plus DCR is implemented (or documented as manual) based on the Phase 1 spike
**Depends on**: Phase 2
**Requirements**: AUTH-01, AUTH-02, AUTH-03, AUTH-04, AUTH-05, AUTH-06, DCR-02, DCR-03, DCR-04
**Success Criteria** (what must be TRUE):
  1. A tool method decorated with `[McpAuthorize]` requires a valid Bearer token; calling it without a token returns a standard MCP 401 error
  2. A tool method decorated with `[McpAuthorize(Scope = "dice:roll")]` rejects tokens that lack the required scope
  3. A tool method without `[McpAuthorize]` is accessible without any token (public by default)
  4. Inside a protected tool, code can inject `IMcpAuthContext` and read the caller's claims (subject, scopes, custom claims)
  5. If LogTo supports anonymous DCR: the library auto-registers the client on startup and persists the client_id for reuse. If not: documentation and alternative strategy are complete.
**Plans**: 4 plans

Plans:
- [x] 03-01-PLAN.md — McpAuthorize attribute, IMcpAuthContext, McpAuthContext, and McpAuthorizationFilter with unit tests
- [x] 03-02-PLAN.md — DCR client, persistence, and hosted service for automatic client registration at startup
- [x] 03-03-PLAN.md — Wire auth filter and DCR into AddMcpOAuth2, update DiceServer, integration tests, DCR fallback docs
- [x] 03-04-PLAN.md — Gap closure: fix IMcpAuthContext DI registration to bridge HttpContext.Items for claim hydration

### Phase 4: Demo Server and End-to-End Validation
**Goal**: A working dice server demonstrates both public and protected tools, and the full OAuth2 flow works end-to-end with Keycloak
**Depends on**: Phase 3
**Requirements**: DEMO-01, DEMO-02, DEMO-03, DEMO-04, DEMO-05
**Success Criteria** (what must be TRUE):
  1. The `roll_d6` tool returns a random result (1-6) when called without any authentication
  2. The `roll_xdy` tool accepts parameters x (number of dice) and y (faces per die), returns individual results and a sum, and requires a valid Bearer token with `dice:roll` scope
  3. The demo server starts and accepts connections from any MCP-compatible client
  4. The complete flow works: a client obtains a token from Keycloak, calls `roll_xdy` with the Bearer token, and receives dice results
**Plans**: 2 plans

Plans:
- [ ] 04-01-PLAN.md — Create DiceTools with roll_d6 (public) and roll_xdy (protected), wire into Program.cs, unit and integration tests
- [ ] 04-02-PLAN.md — Keycloak dice:roll scope setup, E2E validation scripts, human verification of full OAuth2 flow

## Progress

**Execution Order:**
Phases execute in numeric order: 1 -> 01.1 -> 2 -> 3 -> 4

| Phase | Plans Complete | Status | Completed |
|-------|----------------|--------|-----------|
| 1. Foundation and DCR Spike | 0/2 | Planning complete | - |
| 01.1. Keycloak + Cloudflare Tunnel | 2/2 | Complete    | 2026-03-21 |
| 2. Discovery, Token Validation, and DI | 0/2 | Planning complete | - |
| 3. Tool-Level Authorization and DCR Implementation | 0/4 | Planning complete | - |
| 4. Demo Server and End-to-End Validation | 0/2 | Planning complete | - |
