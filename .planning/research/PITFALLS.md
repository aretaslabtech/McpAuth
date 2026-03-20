# Domain Pitfalls

**Domain:** MCP OAuth2 Library with Dynamic Client Registration (C# / LogTo)
**Researched:** 2026-03-20
**Confidence:** MEDIUM (based on training data through early 2025; web verification unavailable)

> **Note on confidence:** WebSearch, WebFetch, and Context7 were unavailable during this research. All findings are based on training data covering the MCP specification (2024-11-05 and 2025-03-26 drafts), RFC 7591, LogTo documentation, and C#/.NET OAuth2 ecosystem knowledge. Findings marked LOW should be verified against current spec and LogTo docs before implementation.

---

## Critical Pitfalls

Mistakes that cause rewrites, security vulnerabilities, or spec non-compliance.

### Pitfall 1: Ignoring MCP's Required OAuth2 Metadata Discovery

**What goes wrong:** Developers hardcode authorization server URLs (`/authorize`, `/token`, `/register`) instead of implementing RFC 8414 OAuth2 Authorization Server Metadata discovery. The MCP spec requires that servers advertise their OAuth2 metadata at `/.well-known/oauth-authorization-server` and that clients discover endpoints from there.

**Why it happens:** Standard OAuth2 libraries often assume static configuration. Developers copy patterns from tutorials where URLs are hardcoded in `appsettings.json`.

**Consequences:** The library breaks with any authorization server that uses non-default endpoint paths. LogTo does use standard paths, so this works during dev but fails when someone swaps to a different AS. More critically, an MCP client following the spec will attempt metadata discovery first -- if the MCP server does not proxy or expose metadata correctly, the client never completes auth.

**Prevention:**
- Implement metadata discovery as the first step, not as an afterthought
- The library should fetch `/.well-known/oauth-authorization-server` from LogTo on startup and cache the response
- All endpoint URLs must come from the discovered metadata, never from hardcoded config
- Expose a health check that validates metadata is reachable

**Detection:** Integration tests fail when authorization server URLs change. MCP Inspector (official test tool) reports metadata discovery failure.

**Phase relevance:** Phase 1 (core library foundation). Get this right from day one.

**Confidence:** MEDIUM -- MCP spec drafts clearly require this, but verify the exact discovery path against the latest spec revision.

---

### Pitfall 2: Dynamic Client Registration State Management

**What goes wrong:** The library registers a new client with the authorization server on every startup (or every request), creating orphaned client registrations. Or worse, it stores the `client_id` and `client_secret` from registration but loses them on restart, requiring re-registration and invalidating existing tokens.

**Why it happens:** RFC 7591 Dynamic Client Registration creates a new client_id each time you POST to the registration endpoint. Developers treat it like a stateless call when it is actually a stateful operation that creates persistent server-side state.

**Consequences:**
- LogTo accumulates hundreds of orphaned client registrations
- Existing refresh tokens become invalid after restart (tied to old client_id)
- Rate limiting on the registration endpoint kicks in
- In production, authorization server administrators see polluted client lists

**Prevention:**
- Store DCR responses (`client_id`, `client_secret`, `registration_access_token`, `registration_client_uri`) persistently, even if just to a file
- On startup: check if stored credentials are still valid before re-registering
- Implement RFC 7592 (Dynamic Client Registration Management) if LogTo supports it -- use `registration_access_token` to read/update existing registrations
- Design the library with an `IClientCredentialStore` interface so consumers can plug in their own persistence (file, database, etc.)
- Default implementation: file-based store in a well-known location

**Detection:** Multiple client registrations appearing in LogTo admin panel for the same MCP server. Tokens failing after server restart.

**Phase relevance:** Phase 1. The credential store abstraction is a core architectural decision.

**Confidence:** HIGH -- this is a well-documented RFC 7591 operational concern.

---

### Pitfall 3: Missing or Incorrect PKCE Implementation

**What goes wrong:** MCP spec requires PKCE (Proof Key for Code Exchange, RFC 7636) for the authorization code flow. Developers either skip it entirely, implement only the `plain` challenge method (insecure), or generate the `code_verifier` incorrectly (wrong length, wrong character set, reusing verifiers).

**Why it happens:** Many OAuth2 tutorials predate PKCE or treat it as optional. Some developers confuse PKCE with client authentication (client_secret). With Dynamic Client Registration providing a client_secret, developers assume PKCE is redundant.

**Consequences:** MCP clients that enforce PKCE will fail to authenticate. Authorization servers that require PKCE (LogTo does for public clients) will reject the token exchange. Even if it "works" without PKCE, it is a security vulnerability -- authorization code interception attacks become possible.

**Prevention:**
- Always use `S256` challenge method, never `plain`
- Generate `code_verifier` as a cryptographically random string of 43-128 characters from the unreserved character set `[A-Z] / [a-z] / [0-9] / "-" / "." / "_" / "~"`
- Use `SHA256(code_verifier)` base64url-encoded (no padding) as `code_challenge`
- Never reuse a `code_verifier` across authorization requests
- Unit test the PKCE generation separately with known test vectors

**Detection:** Token exchange returns `invalid_grant` error. MCP Inspector reports PKCE validation failure.

**Phase relevance:** Phase 1 (core auth flow).

**Confidence:** HIGH -- PKCE is a well-specified RFC and MCP spec explicitly requires it.

---

### Pitfall 4: Token Audience and Issuer Validation Gaps

**What goes wrong:** The library validates JWT access tokens but only checks the signature, ignoring `aud` (audience), `iss` (issuer), or `azp` (authorized party) claims. Or it validates them loosely -- e.g., checking `iss` contains the domain instead of exact string match.

**Why it happens:** JWT libraries in C# (e.g., `Microsoft.IdentityModel.Tokens`) require explicit configuration of `ValidAudience` and `ValidIssuer`. If not set, validation passes by default in some configurations. Developers see tokens working and assume validation is complete.

**Consequences:** Token confusion attacks: a token issued for a different MCP server or a different service on the same LogTo instance is accepted. This is a serious security vulnerability. An attacker with a valid token for Service A can access Service B.

**Prevention:**
- Configure `TokenValidationParameters` explicitly:
  - `ValidateAudience = true` with the exact expected audience
  - `ValidateIssuer = true` with the exact LogTo issuer URL
  - `ValidateLifetime = true`
  - `ClockSkew = TimeSpan.FromSeconds(30)` (not the default 5 minutes!)
- The library must require the consumer to specify their expected audience -- no "accept any audience" default
- Validate the `scope` claim against the required scope for the specific tool being accessed
- Log (but do not expose to clients) the reason for token rejection

**Detection:** Security audit finds tokens from other services being accepted. Penetration testing with cross-service tokens succeeds.

**Phase relevance:** Phase 1-2. Token validation is core, but scope-per-tool validation may come in Phase 2.

**Confidence:** HIGH -- this is standard OAuth2 security practice, well-documented.

---

### Pitfall 5: Clock Skew Misconfiguration

**What goes wrong:** The default `ClockSkew` in `Microsoft.IdentityModel.Tokens` is **5 minutes**. This is excessively generous and can allow expired tokens to be accepted for 5 minutes after expiry, or tokens that are "not yet valid" to be accepted 5 minutes early.

**Why it happens:** The 5-minute default exists for legacy compatibility. Developers don't realize it's there, or assume the library has a sensible default.

**Consequences:** In a demo scenario, this is minor. In production, a 5-minute window is a meaningful security gap -- stolen tokens remain valid for 5 extra minutes. Conversely, setting it to zero breaks systems where clocks are slightly out of sync (common in Docker/container environments).

**Prevention:**
- Set `ClockSkew = TimeSpan.FromSeconds(30)` explicitly -- enough for reasonable clock drift, not a security gap
- Document this as a configurable parameter in the library
- Add a startup warning if the MCP server's clock differs significantly from the token issuer (compare `iat` claim with local time)

**Detection:** Expired tokens still being accepted in testing. Time-sensitive tests that should fail are passing.

**Phase relevance:** Phase 1 (token validation setup).

**Confidence:** HIGH -- the 5-minute default is documented in Microsoft's own library.

---

### Pitfall 6: Not Handling the MCP Server as Both Resource Server and OAuth Client

**What goes wrong:** Developers think of the MCP server as only a "resource server" (validates tokens) or only an "OAuth client" (obtains tokens). The MCP architecture requires it to be BOTH: it is an OAuth client that registers itself dynamically and mediates the auth flow, AND a resource server that validates incoming bearer tokens on tool calls.

**Why it happens:** Most OAuth2 tutorials and libraries separate these roles cleanly. An ASP.NET Core app is either `AddAuthentication().AddJwtBearer()` (resource server) or `AddAuthentication().AddOAuth()` (client). Doing both is unusual and the middleware pipeline can conflict.

**Consequences:** The library either handles registration/token acquisition but not validation, or handles validation but expects tokens to magically appear. The dual role creates confusion in the middleware pipeline -- `HttpContext.User` might be populated by the wrong authentication scheme.

**Prevention:**
- Design the library with two explicit components: `McpOAuthClient` (handles DCR, auth flow mediation) and `McpTokenValidator` (validates incoming bearer tokens)
- Use named authentication schemes in ASP.NET Core to avoid conflicts
- Document clearly which component does what
- Integration tests must cover the full round-trip: register client -> user authorizes -> token issued -> token validated on tool call

**Detection:** Authentication middleware conflicts causing 401 on valid tokens or accepting requests without tokens. Confusion in code reviews about which "auth" is being discussed.

**Phase relevance:** Phase 1 (architecture). This is a fundamental design decision.

**Confidence:** MEDIUM -- based on MCP spec understanding and ASP.NET Core auth middleware patterns.

---

## Moderate Pitfalls

### Pitfall 7: LogTo DCR Parameter Mismatches

**What goes wrong:** The DCR registration request sends parameters that LogTo does not support or requires parameters that are omitted. For example, sending `token_endpoint_auth_method: client_secret_jwt` when LogTo only supports `client_secret_basic` and `client_secret_post` for dynamically registered clients.

**Prevention:**
- Discover supported features from LogTo's `/.well-known/openid-configuration` before registering
- Check `registration_endpoint` exists in metadata before attempting DCR
- Check `token_endpoint_auth_methods_supported` and use only a supported method
- Test DCR with the actual LogTo instance early -- do not rely on spec compliance alone
- Handle DCR errors gracefully with meaningful error messages ("LogTo does not support X, try Y")

**Detection:** DCR returns `invalid_client_metadata` error. Auth flow fails at token exchange due to wrong auth method.

**Phase relevance:** Phase 1. Test against real LogTo immediately.

**Confidence:** LOW -- LogTo's DCR support details may have changed. Verify against current LogTo docs.

---

### Pitfall 8: Redirect URI Handling in Headless/CLI Environments

**What goes wrong:** The OAuth2 authorization code flow requires a redirect URI where the user's browser sends the authorization code. MCP servers often run as headless processes (no browser, no local web server). Developers either hardcode `http://localhost:PORT/callback` (which requires spinning up a temporary HTTP listener) or use the `urn:ietf:wg:oauth:2.0:oob` out-of-band redirect (which LogTo may or may not support).

**Prevention:**
- Implement a temporary local HTTP listener that binds to a random port, registers that as the redirect URI during DCR, receives the callback, extracts the code, and shuts down
- Use `http://127.0.0.1` (not `localhost`) -- some OAuth servers treat them differently
- Register multiple redirect URIs during DCR if the port might change
- Consider implementing the device authorization grant (RFC 8628) as a fallback for truly headless environments -- but verify LogTo supports it first
- The MCP spec may define its own callback mechanism -- check the latest spec

**Detection:** Auth flow hangs waiting for callback that never arrives. Port conflicts when multiple MCP servers run simultaneously.

**Phase relevance:** Phase 2. The basic flow works first; headless UX is a refinement.

**Confidence:** MEDIUM -- redirect URI handling is a known OAuth2 pain point, but MCP-specific guidance may exist in newer spec versions.

---

### Pitfall 9: Scope Design -- Too Granular or Too Coarse

**What goes wrong:** The library either uses a single scope for all protected tools (too coarse -- no granular access control) or creates a scope per tool per operation (too granular -- scope explosion, poor UX during consent).

**Prevention:**
- Define scope at the capability level, not the tool level: e.g., `mcp:tools:protected` for basic access, `mcp:tools:admin` for administrative tools
- Let the library consumer define their scope hierarchy via configuration
- Keep the demo simple: one scope (`dice:roll`) for the protected tool
- Document scope design guidelines for library consumers
- Validate requested scopes against a configured allowed set -- never blindly accept any scope the token claims

**Detection:** Users confused by consent screen listing 50 individual tool scopes. Or the opposite: users granted access to everything with a single approval.

**Phase relevance:** Phase 2 (after basic auth works).

**Confidence:** MEDIUM -- scope design is domain-specific, MCP spec may provide guidance.

---

### Pitfall 10: Swallowing OAuth2 Error Responses

**What goes wrong:** The library catches HTTP errors from the authorization server and returns generic "authentication failed" messages, losing the specific OAuth2 error codes (`invalid_client`, `invalid_grant`, `invalid_scope`, `unauthorized_client`, etc.) that are crucial for debugging.

**Prevention:**
- Parse OAuth2 error responses (JSON with `error` and `error_description` fields) per RFC 6749 Section 5.2
- Propagate the specific error code and description through the library's error types
- Log the full error response at DEBUG level
- Return structured error information to library consumers, not just `bool isAuthenticated`
- Map common errors to actionable messages: `invalid_client` -> "DCR credentials may be stale, re-register"

**Detection:** Developers using the library report "auth doesn't work" with no way to diagnose further. Support requests lack error details.

**Phase relevance:** Phase 1. Error handling must be designed from the start.

**Confidence:** HIGH -- standard OAuth2 error handling concern.

---

### Pitfall 11: Bearer Token Leakage in Logs and Error Messages

**What goes wrong:** Access tokens, refresh tokens, or client secrets appear in application logs, error messages, HTTP trace output, or exception stack traces. In C#, `HttpClient` logging at `Trace` level includes full headers including `Authorization: Bearer ...`.

**Prevention:**
- Never log tokens at INFO level or above
- Configure `HttpClient` logging to redact the `Authorization` header
- Use `[SensitiveData]` attributes or custom `ToString()` on types that hold tokens to prevent accidental serialization
- Implement a custom `DelegatingHandler` for `HttpClient` that redacts sensitive headers in logs
- Store tokens in `SecureString` or equivalent where possible (though `SecureString` is deprecated in .NET Core -- at minimum, avoid holding tokens in plain strings longer than necessary)

**Detection:** grep logs for "Bearer ", "client_secret", "refresh_token". Security audit finds tokens in log aggregation systems.

**Phase relevance:** Phase 1. Build secure logging patterns from the start.

**Confidence:** HIGH -- well-known security concern.

---

### Pitfall 12: Refresh Token Rotation Not Handled

**What goes wrong:** LogTo (and many modern OAuth2 servers) implement refresh token rotation: each time you use a refresh token, you get a new one, and the old one is invalidated. If the library stores the old refresh token and retries with it (e.g., after a race condition or crash), the authorization server may invalidate ALL tokens for that client (security measure against token theft).

**Prevention:**
- Always update the stored refresh token immediately after a successful token refresh
- Use atomic write operations when persisting the new refresh token
- Handle the `invalid_grant` error on refresh by initiating a full re-authorization flow, not by retrying
- Serialize refresh token operations -- never have two concurrent refresh requests for the same token
- Consider a token refresh lock/mutex pattern

**Detection:** All tokens suddenly stop working after a refresh. Users are forced to re-authorize unexpectedly.

**Phase relevance:** Phase 2 (token lifecycle management).

**Confidence:** HIGH -- refresh token rotation is well-documented and LogTo uses it.

---

## Minor Pitfalls

### Pitfall 13: Hardcoding the MCP Protocol Version in Auth Flows

**What goes wrong:** The MCP spec evolves. Library hardcodes behavior specific to one spec version (e.g., 2024-11-05) without a way to adapt to newer versions. When the spec changes auth requirements, the library needs a rewrite.

**Prevention:**
- Version the library's MCP compliance explicitly (e.g., `McpOAuthOptions.SpecVersion = "2025-03-26"`)
- Abstract spec-version-dependent behavior behind interfaces
- Document which spec version the library targets

**Detection:** Library stops working with newer MCP clients that follow updated spec.

**Phase relevance:** Phase 1 (architecture decision).

**Confidence:** MEDIUM.

---

### Pitfall 14: Ignoring Token Expiry Before Tool Execution

**What goes wrong:** The library validates the token when the request arrives but the tool takes a long time to execute. By the time the tool returns, the token has expired. If the response includes token-dependent operations (or if middleware checks on response), unexpected failures occur.

**Prevention:**
- Validate token at request time and trust it for the duration of the request (standard pattern)
- For long-running tools, consider a token refresh middleware or warn in docs
- Do not re-validate the token after tool execution

**Detection:** Long-running tool calls fail intermittently with auth errors.

**Phase relevance:** Phase 3 (edge cases).

**Confidence:** MEDIUM.

---

### Pitfall 15: C# Library API Surface -- Leaking Implementation Details

**What goes wrong:** The library exposes internal types (`HttpClient`, `JsonWebKey`, specific JWT handler classes) in its public API. Consumers take dependencies on these, making it impossible to change the internal implementation without breaking changes.

**Prevention:**
- Public API should be interfaces and DTOs only: `IMcpAuthService`, `McpAuthOptions`, `McpAuthResult`
- Use `internal` visibility aggressively; expose only what consumers need
- Follow the .NET library design guidelines: no public fields, sealed classes by default, `ConfigureAwait(false)` on all async calls
- Ship with source-link and XML docs
- Use `[InternalsVisibleTo]` only for the test project

**Detection:** Consumers filing issues about breaking changes when you update internal dependencies.

**Phase relevance:** Phase 1 (API design).

**Confidence:** HIGH -- standard .NET library design guidance.

---

### Pitfall 16: Not Testing with MCP Inspector

**What goes wrong:** The library works with your own test client but fails with the official MCP Inspector tool or real MCP clients (Claude Desktop, etc.) because of subtle spec compliance issues.

**Prevention:**
- Use MCP Inspector as the primary integration test tool from day one
- Test with at least two different MCP clients
- Automate integration tests that run the full auth flow against a real LogTo instance

**Detection:** Works in custom test, fails with MCP Inspector.

**Phase relevance:** Phase 1 (testing strategy). Start testing with real clients immediately.

**Confidence:** MEDIUM -- MCP Inspector availability and capabilities should be verified.

---

## Phase-Specific Warnings

| Phase Topic | Likely Pitfall | Mitigation |
|-------------|---------------|------------|
| Core library foundation | Metadata discovery wrong or missing (Pitfall 1) | Implement RFC 8414 discovery first, verify against LogTo |
| Core library foundation | Dual-role confusion: client vs resource server (Pitfall 6) | Separate components in architecture from day one |
| DCR implementation | Orphaned registrations, lost credentials (Pitfall 2) | Build credential store abstraction before DCR logic |
| DCR implementation | LogTo parameter mismatches (Pitfall 7) | Test against real LogTo within hours, not days |
| Auth flow implementation | PKCE wrong or missing (Pitfall 3) | Unit test PKCE with known test vectors |
| Auth flow implementation | Redirect URI in headless env (Pitfall 8) | Start with localhost listener, iterate |
| Token validation | Audience/issuer gaps (Pitfall 4) | Require explicit audience config, no "accept all" defaults |
| Token validation | 5-minute clock skew default (Pitfall 5) | Override explicitly to 30 seconds |
| Token lifecycle | Refresh token rotation (Pitfall 12) | Serialize refresh operations, atomic persistence |
| API design | Leaky abstractions (Pitfall 15) | Review public API surface before first release |
| Integration testing | Spec compliance gaps (Pitfall 16) | Use MCP Inspector from first integration test |
| Security hardening | Token leakage in logs (Pitfall 11) | Implement redaction from phase 1 |

---

## Sources

- MCP specification drafts (2024-11-05, 2025-03-26) -- training data, not live-verified (MEDIUM confidence)
- RFC 7591 (Dynamic Client Registration) -- stable specification (HIGH confidence)
- RFC 7636 (PKCE) -- stable specification (HIGH confidence)
- RFC 8414 (OAuth2 Authorization Server Metadata) -- stable specification (HIGH confidence)
- RFC 6749 (OAuth2 Framework) -- stable specification (HIGH confidence)
- LogTo documentation on OIDC/DCR -- training data, not live-verified (LOW confidence on LogTo-specific details)
- Microsoft.IdentityModel.Tokens library behavior -- training data (HIGH confidence on clock skew defaults, MEDIUM on current API)
- .NET library design guidelines -- training data (HIGH confidence)

**Gaps requiring verification:**
- LogTo's current DCR support level and specific parameter requirements
- MCP spec latest revision (2025-03-26 or newer) exact OAuth2 requirements
- MCP Inspector tool current capabilities and availability
- LogTo's support for device authorization grant (RFC 8628)
