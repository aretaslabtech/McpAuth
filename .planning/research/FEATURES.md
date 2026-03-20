# Feature Landscape

**Domain:** MCP OAuth2 reusable library (C# / .NET)
**Researched:** 2026-03-20
**Confidence:** MEDIUM (based on training data for MCP spec as of 2025-03; web verification was unavailable -- spec details should be validated against the live MCP specification before implementation)

## Table Stakes

Features the library MUST have. Without these it does not comply with the MCP specification and is unusable.

| Feature | Why Expected | Complexity | Notes |
|---------|--------------|------------|-------|
| **Authorization Server Metadata Discovery** | MCP spec requires clients/servers to discover OAuth2 endpoints via `/.well-known/oauth-authorization-server` (RFC 8414). The library must fetch and cache this metadata. | Medium | LogTo exposes `/.well-known/openid-configuration` (OIDC Discovery). MCP spec also requires checking the OAuth2 AS metadata endpoint. Library must handle both discovery URLs. |
| **Dynamic Client Registration (RFC 7591)** | MCP mandates that servers support DCR so that MCP clients (like Claude Desktop, Cursor, etc.) can register themselves on first connection without manual setup. This is non-negotiable. | High | The registration endpoint is discovered from AS metadata. Must send `client_name`, `redirect_uris`, `grant_types`, `response_types`, `token_endpoint_auth_method`. Must store the returned `client_id` and optional `client_secret`. |
| **Authorization Code Flow with PKCE** | MCP spec requires the Authorization Code grant with PKCE (RFC 7636). Implicit flow is NOT permitted. PKCE is mandatory even for confidential clients. | Medium | `code_challenge_method` must be `S256`. Library does not run the browser redirect itself (that is the MCP client's job), but must validate the resulting token. |
| **Token Validation (Bearer tokens)** | The MCP server receives Bearer tokens from clients in the `Authorization` header. The library must validate these tokens -- either via JWT signature verification (using JWKS from the AS) or via token introspection. | High | JWT validation is the primary path: fetch JWKS from AS metadata `jwks_uri`, validate `iss`, `aud`, `exp`, `iat`, `scope`. Introspection (RFC 7662) is a fallback but not preferred for performance. |
| **Scope Enforcement** | MCP tools marked as protected must require specific OAuth2 scopes. The library must check that the token's `scope` claim includes the required scope(s) for the requested tool. | Medium | Scopes should be configurable per-tool. Convention: `mcp:tool:<toolname>` or similar, but the library should not impose a naming convention -- let the developer define scopes. |
| **HTTP Transport Integration** | MCP over HTTP (SSE or Streamable HTTP) is the transport where OAuth2 applies. The library must integrate as ASP.NET Core middleware/authentication handler that intercepts HTTP requests, extracts Bearer tokens, and validates them before the MCP handler runs. | High | Must work with the official C# MCP SDK's HTTP transport. Stdio transport does not use OAuth2. |
| **Protected Metadata Endpoint** | MCP spec defines that the server must advertise which tools require authentication. The `tools/list` response includes metadata about required auth. Clients use this to know they need to authenticate before calling certain tools. | Low | Each tool's listing should include auth requirement info. The library generates this from the tool's protection attributes. |
| **401/403 Response Handling** | When a client calls a protected tool without a valid token, the server must return proper HTTP 401 (Unauthorized) with a `WWW-Authenticate` header pointing to the AS metadata URL. This triggers the client's OAuth2 flow. | Medium | The `WWW-Authenticate` header must include `Bearer` scheme and `resource_metadata` parameter pointing to the server's protected resource metadata (RFC 9728). |
| **Protected Resource Metadata (RFC 9728)** | MCP 2025-03-26 spec requires the server to expose `/.well-known/oauth-protected-resource` describing itself as a protected resource: which AS it trusts, what scopes it supports, etc. | Medium | This endpoint lets MCP clients discover the authorization server without prior configuration. It is the entry point of the entire auth flow. |

## Differentiators

Features that make this library notably better than a hand-rolled implementation. Not required by the spec, but dramatically improve developer experience.

| Feature | Value Proposition | Complexity | Notes |
|---------|-------------------|------------|-------|
| **`[RequireScope("scope")]` Attribute** | Developers mark a tool method with an attribute; the library handles everything else. Zero boilerplate auth code in the tool itself. One line declares protection. | Medium | Inspired by ASP.NET `[Authorize(Policy = "...")]`. Should work as a decorator on MCP tool methods. Integrates with the MCP SDK's tool registration. |
| **`[McpPublic]` / no-attribute = public** | Explicit opt-in to protection (not opt-out). Tools are public by default unless decorated with `[RequireScope]`. This matches the project's demo pattern: one public tool, one protected. | Low | Convention over configuration. Less surprise for developers. |
| **Automatic JWKS Caching and Rotation** | JWKS fetched once, cached, and automatically refreshed when a `kid` is not found (key rotation). Avoids hammering the AS on every request. | Medium | Use `Microsoft.IdentityModel.Tokens` `JsonWebKeySet` with a background refresh timer. Handle `kid` miss gracefully by re-fetching once. |
| **Minimal Configuration Builder** | One-liner setup: `services.AddMcpOAuth2(options => { options.Authority = "https://logto.local"; })`. Everything else is discovered automatically from AS metadata. | Medium | Pattern: provide authority URL, library discovers all endpoints, JWKS, and registration endpoint automatically. Optional overrides for non-standard setups. |
| **Health Check / Connectivity Validation** | On startup, verify the AS is reachable, metadata is valid, JWKS is fetchable. Fail fast with clear error messages instead of mysterious 500s at runtime. | Low | Run during `IHostedService` startup or first request. Log warnings if AS is unreachable. |
| **Structured Logging** | Log auth events (token validation success/failure, DCR registration, metadata discovery) using `ILogger<T>` with structured properties. Makes debugging auth issues straightforward. | Low | Use ASP.NET Core's logging abstractions. Include correlation IDs, scope names, token claims (sanitized). |
| **Token Claims Extraction** | After validation, inject the validated claims into the MCP tool context so tools can access `userId`, `scopes`, `clientId` without parsing the token themselves. | Low | Populate `ClaimsPrincipal` on the HTTP context. Provide a helper like `context.GetMcpUser()` for convenient access within tool methods. |
| **Automatic Protected Resource Metadata Generation** | Auto-generate the `/.well-known/oauth-protected-resource` JSON from the registered tools and their scope requirements. Developer never writes this JSON manually. | Medium | Scan all registered tools with `[RequireScope]`, collect unique scopes, generate the metadata document with the configured AS as the authorization server. |

## Anti-Features

Features to deliberately NOT build in v1. Either out of scope per PROJECT.md or premature optimization.

| Anti-Feature | Why Avoid | What to Do Instead |
|--------------|-----------|-------------------|
| **Multi-tenant / Multiple Authorization Servers** | Explicitly out of scope in PROJECT.md. Adds significant complexity (AS selection per request, multiple JWKS caches, routing logic). | Hardcode single AS authority in config. Design interfaces so multi-tenant could be added later without breaking changes, but do not implement it. |
| **Token Persistence / Session Storage** | Out of scope. In-memory state is sufficient for the demo. Persistence adds database dependencies and cache invalidation complexity. | Tokens live in memory only. Document that production deployments may want to add persistence. |
| **Client-Side OAuth2 Flow (Browser Redirect)** | The MCP CLIENT handles the browser redirect, authorization code exchange, and token acquisition. The MCP SERVER (this library) only validates tokens it receives. Building client-side flows confuses the architecture. | Library is server-side only: validate incoming tokens, enforce scopes. Client-side is the MCP client SDK's job. |
| **Custom Authorization Server Implementation** | This library is NOT an authorization server. It delegates to LogTo (or any compliant AS). Do not build token issuance, user management, or consent screens. | Integrate with external AS via standard OAuth2/OIDC protocols. |
| **Admin UI / Dashboard** | Explicitly out of scope. No web panel for managing registrations, viewing tokens, etc. | Rely on LogTo's built-in admin console for AS management. Library provides logging for observability. |
| **Refresh Token Handling** | Server-side does not need refresh tokens. The MCP client manages its own token lifecycle (refreshing, re-authenticating). The server just validates what it receives. | Validate the access token presented. If expired, return 401. Client handles refresh. |
| **Custom Scope Naming Convention Enforcement** | Do not impose `mcp:tool:*` or any specific scope naming pattern. Different organizations have different conventions. | Accept arbitrary scope strings. Provide examples in docs but no enforcement. |
| **Rate Limiting / Throttling** | Separate concern. Auth library should not own rate limiting. | Let the hosting application handle rate limiting with standard ASP.NET middleware. |
| **Certificate-Based Client Auth (mTLS)** | MCP spec does not require mTLS for tool-level auth. Adds TLS configuration complexity that is orthogonal to OAuth2 flows. | Use Bearer token authentication only. mTLS can be layered at the infrastructure level if needed. |

## Feature Dependencies

```
Protected Resource Metadata -.well-known endpoint
    --> AS Metadata Discovery (must know which AS to reference)
        --> JWKS Fetch (discovered from AS metadata)
            --> Token Validation (uses JWKS to verify JWT signatures)
                --> Scope Enforcement (reads scopes from validated token)
                    --> [RequireScope] Attribute (declares required scopes per tool)

Dynamic Client Registration
    --> AS Metadata Discovery (must discover registration_endpoint)

401 Response with WWW-Authenticate
    --> Protected Resource Metadata (referenced in the header)

Automatic PRM Generation
    --> [RequireScope] Attribute scanning (collects all declared scopes)
```

Core dependency chain: **Protected Resource Metadata --> AS Metadata Discovery --> JWKS --> Token Validation --> Scope Enforcement --> Tool Attributes**

Dynamic Client Registration is parallel but also depends on AS Metadata Discovery.

## MCP OAuth2 Specification Requirements (Detail)

### The MCP Authorization Flow (Server Perspective)

1. **Client discovers the server** and calls any endpoint (e.g., `tools/list`).
2. **Server responds with protected resource metadata** at `/.well-known/oauth-protected-resource` (or the client discovers it). This tells the client which AS to use.
3. **Client discovers the AS** via `/.well-known/oauth-authorization-server` on the AS host.
4. **Client registers dynamically** via the AS's `registration_endpoint` (RFC 7591) if it does not have a `client_id` yet.
5. **Client performs Authorization Code + PKCE flow** with the AS, gets an access token.
6. **Client calls the protected tool** with `Authorization: Bearer <token>`.
7. **Server validates the token** (JWT signature via JWKS, claims, scopes).
8. **Server enforces scopes** and either executes the tool or returns 403.

The library handles steps 2, 7, and 8. Steps 3-5 are the client's responsibility. Step 6 is standard HTTP.

### Dynamic Client Registration (RFC 7591) -- What the Library Needs

The library itself does NOT perform DCR -- the MCP client does. However, the library must:
- Ensure the AS supports DCR (check `registration_endpoint` in AS metadata).
- Document/validate that LogTo has DCR enabled.
- The Protected Resource Metadata should reference an AS that supports DCR.

If the library were to also include a client component (for testing), DCR would involve:
- POST to `registration_endpoint` with: `redirect_uris`, `client_name`, `grant_types: ["authorization_code"]`, `response_types: ["code"]`, `token_endpoint_auth_method: "none"` (public client) or `"client_secret_post"`.
- Store the response: `client_id`, `client_secret` (if confidential), `registration_access_token`.

### LogTo Specifics

LogTo (as of 2025) supports:
- **OIDC Discovery**: `/.well-known/openid-configuration` -- standard endpoint, includes all OAuth2 endpoints.
- **Authorization Code + PKCE**: Fully supported.
- **JWT Access Tokens**: LogTo issues JWTs as access tokens (opaque tokens are also possible depending on config).
- **JWKS Endpoint**: Exposed at `/oidc/jwks`.
- **Dynamic Client Registration**: LogTo supports RFC 7591 via its Management API or can be enabled as an OIDC feature. **LOW confidence -- must be verified against the actual LogTo instance.** Some LogTo versions require enabling DCR explicitly.
- **Scopes/Permissions**: LogTo supports custom API resources with scopes (permissions). You define an "API Resource" (e.g., `https://mcp-dice.local/`) with scopes (e.g., `roll_dice`), then tokens issued for that resource include those scopes.
- **`aud` claim**: LogTo includes `aud` in JWTs when an API Resource is specified. This is important for token validation -- the library must check `aud` matches the server's resource identifier.

**Validation needed**: Confirm LogTo's DCR is accessible without pre-authentication (MCP requires that unknown clients can register). If LogTo requires a management API key for DCR, a proxy or configuration may be needed.

## MVP Recommendation

### Must build first (Phase 1 -- Library Core):
1. **AS Metadata Discovery** -- fetch and cache `/.well-known/openid-configuration` from LogTo
2. **JWKS fetching and caching** -- download signing keys for token validation
3. **JWT Token Validation** -- validate Bearer tokens (signature, issuer, audience, expiry)
4. **Scope Enforcement** -- check token scopes against required scopes
5. **`[RequireScope]` Attribute** -- declarative tool protection
6. **Protected Resource Metadata endpoint** -- `/.well-known/oauth-protected-resource`
7. **401 WWW-Authenticate responses** -- proper challenge when unauthenticated

### Build second (Phase 2 -- Demo + Integration):
8. **ASP.NET Core middleware integration** -- `services.AddMcpOAuth2(...)` builder
9. **Demo server**: public `roll_1d6` tool + protected `roll_xdy` tool
10. **Claims extraction helper** -- `context.GetMcpUser()`

### Defer:
- **Multi-tenant support**: Design interfaces cleanly but do not implement
- **Token introspection fallback**: Only needed if LogTo issues opaque tokens (verify first)
- **Client-side test harness**: Nice to have but not part of the core library

## Confidence Notes

| Claim | Confidence | Rationale |
|-------|------------|-----------|
| MCP requires OAuth2 Authorization Code + PKCE | MEDIUM | Based on MCP spec knowledge from training data (2024-2025). Spec may have evolved. Verify against live spec. |
| MCP requires Protected Resource Metadata (RFC 9728) | MEDIUM | Added in MCP 2025-03-26 draft. Verify this is in the version being targeted. |
| MCP requires Dynamic Client Registration | MEDIUM | Core MCP spec requirement. Verify against live spec. |
| LogTo supports OIDC Discovery | HIGH | Standard LogTo feature, well-documented. |
| LogTo supports DCR without management API auth | LOW | Must be verified. Some OIDC providers require admin setup to enable open DCR. |
| JWT validation via JWKS is the primary token validation path | HIGH | Standard OAuth2/OIDC pattern. LogTo issues JWTs. |
| `[Authorize]`-style attributes work for MCP tool methods | MEDIUM | Depends on how the C# MCP SDK registers tool handlers. May need custom integration. |

## Sources

- MCP Specification (training data, spec.modelcontextprotocol.io -- not fetched live, MEDIUM confidence)
- RFC 7591 - OAuth 2.0 Dynamic Client Registration Protocol (IETF standard, HIGH confidence on protocol details)
- RFC 7636 - Proof Key for Code Exchange (PKCE) (IETF standard, HIGH confidence)
- RFC 8414 - OAuth 2.0 Authorization Server Metadata (IETF standard, HIGH confidence)
- RFC 9728 - OAuth 2.0 Protected Resource Metadata (IETF standard, HIGH confidence on protocol, MEDIUM on MCP requiring it)
- LogTo documentation (training data, docs.logto.io -- not fetched live, MEDIUM confidence)

**IMPORTANT**: Web search and fetch tools were unavailable during this research. All MCP spec details and LogTo capabilities are from training data (cutoff ~May 2025). The first implementation task should include verifying the live MCP spec and LogTo's actual DCR capabilities before writing code.
