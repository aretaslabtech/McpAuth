# Research Summary

**Project:** MCP OAuth2 Library for C#
**Synthesized:** 2026-03-20
**Researcher:** gsd-synthesizer
**Status:** Ready for roadmap

---

## Executive Summary

This project delivers a reusable C# library that adds OAuth2 authorization to any MCP (Model Context Protocol) server. The MCP specification (2025-03-26 revision) defines a specific OAuth2 profile: the MCP server acts as a Resource Server that validates Bearer tokens and exposes Protected Resource Metadata (RFC 9728) pointing clients to the Authorization Server. The official C# MCP SDK (`ModelContextProtocol` NuGet, Tier 1 official) combined with ASP.NET Core JWT Bearer authentication provides a well-documented, idiomatic foundation — there is an official reference implementation (`github.com/localden/min-cs-mcp-auth`) to follow. The recommended stack (C# 13 / .NET 9 / ASP.NET Core 9 / `ModelContextProtocol` + `ModelContextProtocol.AspNetCore`) is settled with HIGH confidence across all components except the MCP C# SDK's tool-dispatch extension points, which need hands-on verification.

The core design challenge is achieving tool-level mixed authorization: some MCP tools are public (no token required), others are protected (require valid Bearer token with correct scope). MCP shares a single HTTP endpoint for all tool calls, making HTTP-level route policies insufficient. The recommended solution is a `[McpAuthorize]` attribute inspected by a tool-dispatch interceptor in the library, mirroring the familiar ASP.NET `[Authorize]` pattern. This interceptor hooks into the MCP SDK's tool invocation pipeline — the exact API surface for that hook is the highest-uncertainty technical question and must be verified in Phase 1.

The primary systemic risk is LogTo's Dynamic Client Registration (DCR) support. The MCP spec mandates DCR so unknown MCP clients can self-register. LogTo may support DCR only through its Management API (authenticated) rather than anonymous RFC 7591 registration. If so, a DCR proxy endpoint must be built into the MCP server. Resolving this blocker early (first day of Phase 1) determines whether the happy path is available or whether a fallback architecture is needed. All other risks are well-understood OAuth2 security hygiene: strict audience/issuer validation, PKCE enforcement, clock skew control (30s not the 5-min default), and credential persistence for DCR state.

---

## Key Findings

### From STACK.md

| Technology | Rationale | Confidence |
|------------|-----------|------------|
| .NET 9 / C# 13 | Current release, MCP SDK requires 8+; use 9 for demo | HIGH |
| `ModelContextProtocol` + `ModelContextProtocol.AspNetCore` | Tier 1 official SDK; provides `AddMcpServer()`, `MapMcp()`, `RequireAuthorization()`, and MCP-specific auth challenge scheme | HIGH |
| `Microsoft.AspNetCore.Authentication.JwtBearer` | Official C# MCP auth sample uses JWT Bearer (not token introspection); local JWT validation is faster and avoids per-request network calls | HIGH |
| LogTo (local OIDC) | Already deployed; exposes standard OIDC Discovery; JWT access tokens with `aud` claim | HIGH (OIDC) / LOW (DCR) |
| System.Text.Json | Default in ASP.NET Core and MCP SDK; do not add Newtonsoft.Json | HIGH |
| xUnit + NSubstitute | Standard testing; NSubstitute avoids Castle proxy issues | HIGH |

**Do NOT use:** IdentityModel, Duende IdentityServer, Microsoft.Identity.Web, token introspection as primary validation path, Newtonsoft.Json.

**Project structure:** 4 projects — `McpOAuth2.Core` (class lib), `McpOAuth2.AspNetCore` (integration layer), `McpOAuth2.Demo` (dice server), `McpOAuth2.Tests` (xUnit).

**Critical version note:** The `ModelContextProtocol` package is prerelease — install with `--prerelease` flag and pin to the version current at implementation time.

---

### From FEATURES.md

**Table Stakes (must have for spec compliance):**

| Feature | Complexity |
|---------|------------|
| Protected Resource Metadata endpoint (`/.well-known/oauth-protected-resource`) | Low-Medium |
| AS Metadata Discovery (RFC 8414 / OIDC Discovery from LogTo) | Medium |
| JWT Token Validation (JWKS, issuer, audience, expiry, scope) | High |
| Scope Enforcement per protected tool | Medium |
| `[RequireScope]` / `[McpAuthorize]` attribute on tool methods | Medium |
| 401 + `WWW-Authenticate` challenge with `resource_metadata` URI | Medium |
| HTTP Transport Integration (ASP.NET Core middleware) | High |
| DCR support verification (library ensures AS supports it; MCP clients perform actual DCR) | High |

**Differentiators (makes the library excellent, not just compliant):**

- One-liner DI setup: `services.AddMcpOAuth2(options => { options.Authority = "..."; })`
- Automatic JWKS caching with key-rotation handling
- Automatic Protected Resource Metadata generation from registered tool attributes
- Structured logging via `ILogger<T>` with token event tracking
- `IMcpAuthContext` injectable into tool methods for claim access
- Health check that validates AS reachability on startup

**Anti-features (explicitly excluded from v1):**

- Multi-tenant / multiple authorization servers
- Token persistence beyond in-memory
- Client-side OAuth2 flow (browser redirects — that is the MCP client's job)
- Custom authorization server implementation
- Admin UI, refresh token handling, mTLS, rate limiting

**MVP build order:** AS Metadata Discovery → JWKS → JWT Validation → Scope Enforcement → Attribute → PRM Endpoint → 401 Challenges → ASP.NET Core Middleware → Demo Server → Claims Extraction.

---

### From ARCHITECTURE.md

**Core architectural pattern:** The library is a Resource Server only. It does not issue tokens, run user login UI, or perform the client-side OAuth2 redirect dance. It does three things:

1. Serves `/.well-known/oauth-protected-resource` (tells clients where to authenticate).
2. Validates incoming Bearer tokens using JWKS cached from LogTo.
3. Enforces `[McpAuthorize]` attribute at tool-dispatch time.

**Token validation happens once per HTTP request** in ASP.NET Core authentication middleware. The tool-dispatch interceptor does only cheap claim checks (is authenticated? has required scope?), never re-validates the JWT cryptographically.

**Key interfaces:**

- `McpOAuth2Options` — configuration POCO (`AuthorizationServerUrl`, `ResourceIdentifier`, scopes, `ClockSkew`)
- `McpOAuth2Extensions.AddMcpOAuth2()` — DI registration
- `McpOAuth2Extensions.MapMcpOAuth2Metadata()` — endpoint mapping
- `McpAuthorizeAttribute` — marks tool methods as protected, optional `Scope` property
- `IMcpAuthContext` — scoped service injectable into tools, exposes `User`, `Scopes`, `Subject`, `IsAuthenticated`

**Patterns to follow:**

- ASP.NET Core Service Extension Pattern (`AddX()` / `MapX()`)
- Options Pattern with `ValidateOnStart()` to fail fast on misconfiguration
- Scoped `IMcpAuthContext` populated from `HttpContext.User` per request

**Anti-patterns to avoid:**

- Coupling library to LogTo-specific behavior (library must be auth-server-agnostic via standard OIDC)
- Separate HTTP endpoints per MCP tool (MCP uses one shared HTTP endpoint)
- Manual JWT parsing in tool methods
- Synchronous or per-request JWKS fetches

**Lowest-confidence architecture item:** The exact SDK API surface for intercepting MCP tool dispatch before execution. Three fallback strategies are documented if the SDK does not expose an interceptor.

**Suggested build order (from ARCHITECTURE.md):**

1. Foundation — library skeleton, options model, DI extension, PRM endpoint, public demo tool
2. Token Validation — JWT Bearer auth, JWKS caching, `IMcpAuthContext`
3. Tool Authorization — `[McpAuthorize]` attribute, dispatch interceptor, scope checks, 401 challenges
4. Demo Completion — protected `RollXdY` tool, end-to-end test with real client, LogTo config

---

### From PITFALLS.md

**Top pitfalls with prevention strategies:**

| Pitfall | Severity | Phase | Prevention |
|---------|----------|-------|------------|
| Skipping RFC 8414 AS Metadata Discovery (hardcoding URLs) | CRITICAL | Phase 1 | Implement metadata discovery first; all endpoint URLs come from discovered metadata, never from hardcoded config |
| DCR credential state loss on restart (creating orphaned clients) | CRITICAL | Phase 1 | Build `IClientCredentialStore` abstraction; persist `client_id`, `client_secret`, `registration_access_token` to file at minimum |
| PKCE missing or using `plain` instead of `S256` | CRITICAL | Phase 1 | Always use `S256`; unit test PKCE with known test vectors; never reuse `code_verifier` |
| Loose `aud`/`iss` token validation | CRITICAL | Phase 1-2 | Require consumer to specify exact audience; set `ValidateAudience = true`, `ValidateIssuer = true`; reject "accept any audience" configuration |
| Default 5-minute `ClockSkew` | HIGH | Phase 1 | Override to `TimeSpan.FromSeconds(30)` explicitly in `TokenValidationParameters` |
| MCP server dual-role confusion (OAuth client AND resource server) | HIGH | Phase 1 | Separate `McpOAuthClient` component from `McpTokenValidator` from architecture day one; use named ASP.NET auth schemes |
| LogTo DCR parameter mismatches | MODERATE | Phase 1 | Test DCR against real LogTo instance within hours of starting Phase 1; discover `token_endpoint_auth_methods_supported` before registering |
| Bearer token leakage in logs | MODERATE | Phase 1 | Redact `Authorization` header in `HttpClient` logging from day one; custom `DelegatingHandler` for redaction |
| Refresh token rotation not handled | MODERATE | Phase 2 | Serialize refresh operations; atomic persistence of new token; treat `invalid_grant` on refresh as full re-auth trigger |
| Leaky public API surface | MODERATE | Phase 1 | Public API = interfaces + DTOs only; mark internals with `internal`; use `[InternalsVisibleTo]` for test project only |

**Verification gaps requiring real-world validation before implementation:**

- LogTo's current DCR support (anonymous vs. management API only)
- MCP C# SDK's exact tool dispatch extension point API
- MCP Inspector tool availability and test capabilities
- Latest MCP spec revision OAuth2 requirements

---

## Implications for Roadmap

### Recommended Phase Structure

The architecture research provides a clear 4-phase dependency chain. The pitfalls research reinforces starting with security-critical foundations before adding features.

---

**Phase 1: Foundation and Security Baseline**

*Rationale:* Everything else depends on this. The metadata endpoint tells clients where to auth. JWT validation is the security core. Getting these wrong requires rewrites.

Delivers:
- Working MCP server with public `Roll1d6` tool (validates SDK setup)
- `/.well-known/oauth-protected-resource` endpoint (validates client discovery)
- JWT Bearer auth wired up with correct `TokenValidationParameters` (issuer, audience, 30s clock skew)
- JWKS caching from LogTo
- `AddMcpOAuth2()` DI extension with `ValidateOnStart()`
- `IClientCredentialStore` abstraction with file-based default
- DCR capability verification against real LogTo instance
- Secure logging patterns (redacted Authorization headers)

Features from FEATURES.md: AS Metadata Discovery, JWKS Fetch, JWT Token Validation, PRM Endpoint.

Pitfalls to actively prevent: #1 (metadata discovery), #4 (audience/issuer gaps), #5 (clock skew), #6 (dual-role architecture), #10 (error handling), #11 (token leakage), #15 (API surface).

Research flag: **NEEDS PHASE RESEARCH** — Verify MCP C# SDK tool dispatch interceptor API, LogTo DCR parameter requirements, and live MCP spec before writing code.

---

**Phase 2: Tool-Level Authorization**

*Rationale:* Once token validation works, adding per-tool enforcement is the core library feature. Requires Phase 1 (validated tokens) to be solid.

Delivers:
- `[McpAuthorize]` attribute with optional `Scope` property
- `McpToolAuthFilter` interceptor registered in SDK tool dispatch pipeline
- Scope enforcement (token `scope` claim vs. required scope)
- 401 + `WWW-Authenticate` challenge responses with `resource_metadata` URI
- `IMcpAuthContext` scoped service, injectable into protected tools
- Protected `RollXdY` tool in demo server

Features from FEATURES.md: Scope Enforcement, `[RequireScope]` Attribute, `[McpPublic]` convention, HTTP Transport Integration, 401/403 Response Handling.

Pitfalls to actively prevent: #8 (redirect URI in headless environments), #9 (scope granularity design), #12 (refresh token rotation).

Research flag: **STANDARD PATTERNS** — ASP.NET attribute-based authorization is well-documented. Main uncertainty (SDK interception point) is resolved in Phase 1.

---

**Phase 3: Developer Experience and Robustness**

*Rationale:* After the core works, make it excellent: automatic metadata generation, startup health checks, structured logging, claims extraction helper.

Delivers:
- Automatic PRM JSON generation from registered tool attribute scanning
- `context.GetMcpUser()` claims extraction helper
- Startup health check: validates AS reachable, JWKS fetchable, metadata valid
- Structured logging with correlation IDs and sanitized claims
- Complete integration test suite using `Microsoft.AspNetCore.Mvc.Testing`
- Snapshot tests for JSON-RPC message serialization

Features from FEATURES.md: Automatic PRM Generation, Health Check, Structured Logging, Token Claims Extraction, Minimal Configuration Builder.

Pitfalls to actively prevent: #13 (MCP spec version hardcoding), #14 (token expiry during long tool execution), #16 (MCP Inspector testing).

Research flag: **STANDARD PATTERNS** — all are established .NET patterns.

---

**Phase 4: End-to-End Validation and Library Polish**

*Rationale:* Validate the full OAuth2 flow with a real MCP client. Polish the library for release: XML docs, source link, NuGet packaging, README.

Delivers:
- Full end-to-end test: MCP client performs DCR → auth code + PKCE → token → protected tool call
- MCP Inspector test run confirming spec compliance
- NuGet package configuration (`McpOAuth2.Core`, `McpOAuth2.AspNetCore`)
- XML documentation on all public API members
- Source Link enabled for debugging
- `appsettings.json` documentation for LogTo configuration
- Fallback DCR proxy endpoint if LogTo anonymous DCR is unavailable

Features from FEATURES.md: all table stakes validated end-to-end.

Pitfalls to actively prevent: #2 (DCR state management production validation), #3 (PKCE validation with real client).

Research flag: **NEEDS PHASE RESEARCH** — Verify MCP Inspector setup and real-client test procedure before the phase begins.

---

### Critical Decision Point Before Phase 1 Begins

**LogTo DCR Status** (LOW confidence, HIGH impact):

The first technical task in Phase 1 must be: hit the real LogTo instance and check `/.well-known/openid-configuration` for `registration_endpoint`. If it exists, attempt an anonymous DCR registration. The result determines architecture:

- DCR works anonymously → happy path, library is purely server-side resource server
- DCR requires management API key → implement DCR proxy endpoint in the demo server; document as required pattern for library consumers

Do not begin library code until this is resolved. It takes 30 minutes and prevents a potential Phase 1 rewrite.

---

## Confidence Assessment

| Area | Confidence | Basis |
|------|------------|-------|
| Stack (C# / .NET / SDK) | HIGH | Official MCP Tier 1 SDK, official auth sample, stable ASP.NET Core JWT Bearer |
| MCP Spec OAuth2 Requirements | MEDIUM | Training data through 2025-03-26 draft; not live-verified; verify before Phase 1 |
| Architecture Patterns | HIGH | Well-established ASP.NET Core patterns; only SDK intercept point is uncertain |
| SDK Tool Dispatch Intercept API | LOW | SDK is actively evolving prerelease; must verify hands-on in Phase 1 |
| LogTo DCR Support | LOW | Not verifiable from documentation; must test against real instance |
| LogTo OIDC (non-DCR) | HIGH | Standard LogTo feature, well-documented in training data |
| JWT Validation (token security) | HIGH | Standard ASP.NET Core; `Microsoft.IdentityModel.Tokens` behavior well-known |
| Pitfall Mitigations | HIGH | All are standard OAuth2 / .NET security practices; RFCs are stable |

**Overall confidence: MEDIUM-HIGH.** The stack and architecture are well-settled. The two LOW-confidence items (LogTo DCR, SDK intercept API) are both day-one Phase 1 tasks that unblock with a single hands-on check.

---

## Gaps to Address During Planning

1. **LogTo DCR anonymous support** — resolve in first Phase 1 task; determines whether DCR proxy is needed
2. **MCP C# SDK tool dispatch interception API** — verify what `ModelContextProtocol` exposes for pre-execution hooks; three fallback strategies documented in ARCHITECTURE.md
3. **Live MCP spec version** — confirm the exact OAuth2 requirements in the current spec before writing compliance code; training data covers 2025-03-26 draft
4. **MCP Inspector availability** — locate and set up the official MCP Inspector tool for integration testing; required for spec compliance validation
5. **LogTo `aud` claim behavior** — confirm LogTo includes `aud` in JWT when an API Resource is configured; required for token validation to work correctly

---

## Research Flags by Phase

| Phase | Research Needed? | Reason |
|-------|-----------------|--------|
| Phase 1: Foundation | YES — run `/gsd:research-phase` | SDK intercept API, LogTo DCR, live MCP spec must be verified before writing code |
| Phase 2: Tool Authorization | NO — standard patterns | ASP.NET attribute-based auth is established; uncertainty resolved in Phase 1 |
| Phase 3: DX and Robustness | NO — standard patterns | All are well-documented .NET patterns |
| Phase 4: E2E Validation | YES — run `/gsd:research-phase` | MCP Inspector setup, NuGet packaging requirements, real-client test procedure |

---

## Sources (Aggregated)

| Source | Type | Confidence |
|--------|------|------------|
| MCP Official SDKs page (modelcontextprotocol.io/docs/sdk) | Live documentation | HIGH |
| MCP Build Server tutorial — C# tab | Live documentation | HIGH |
| MCP Authorization tutorial — C# tab | Live documentation | HIGH |
| Official C# MCP Auth sample (github.com/localden/min-cs-mcp-auth) | Reference implementation | HIGH |
| MCP Authorization specification (modelcontextprotocol.io/specification/draft/basic/authorization) | Specification | HIGH (structure) / MEDIUM (currency) |
| RFC 7591 — Dynamic Client Registration | IETF Standard | HIGH |
| RFC 7636 — PKCE | IETF Standard | HIGH |
| RFC 8414 — Authorization Server Metadata | IETF Standard | HIGH |
| RFC 9728 — Protected Resource Metadata | IETF Standard | MEDIUM (verify MCP references it) |
| RFC 6749 — OAuth2 Framework | IETF Standard | HIGH |
| LogTo documentation | Training data (not live-verified) | MEDIUM (OIDC) / LOW (DCR specifics) |
| ASP.NET Core JWT Bearer documentation | Training data | HIGH |
| Microsoft.IdentityModel.Tokens library | Training data | HIGH |
| .NET library design guidelines | Training data | HIGH |

**Important caveat:** Web search and fetch tools were unavailable during research. MCP spec details and LogTo-specific behavior are from training data (cutoff ~early 2025). The first Phase 1 task must include live verification of the MCP spec and LogTo capabilities before writing production code.
