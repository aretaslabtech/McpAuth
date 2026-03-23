---
phase: 03-tool-level-authorization-and-dcr
verified: 2026-03-22T09:10:00Z
status: passed
score: 9/9 must-haves verified
re_verification:
  previous_status: gaps_found
  previous_score: 8/9
  gaps_closed:
    - "Inside a protected tool, IMcpAuthContext exposes Subject, Scopes, Email, PreferredUsername, RealmRoles, Claims (AUTH-06)"
  gaps_remaining: []
  regressions: []
---

# Phase 03: Tool-Level Authorization and DCR Verification Report

**Phase Goal:** Individual MCP tools can be marked as protected with an attribute, and the library enforces token and scope requirements at tool dispatch time, plus DCR is implemented (or documented as manual) based on the Phase 1 spike.
**Verified:** 2026-03-22T09:10:00Z
**Status:** passed
**Re-verification:** Yes — after gap closure (plan 03-04 closed the AUTH-06 DI bridge gap)

---

## Goal Achievement

### Observable Truths

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | A tool decorated with [McpAuthorize] rejects calls without a valid Bearer token | VERIFIED | McpAuthorizationFilter.cs L48-58: checks `!authContext.IsAuthenticated`, returns IsError=true "Authentication required". 8 McpAuthorizeFilterTests pass. |
| 2 | A tool decorated with [McpAuthorize(Scopes=["dice:roll"])] rejects tokens missing that scope | VERIFIED | McpAuthorizationFilter.cs L62-83: iterates Scopes, reports missing. ProtectedTool_WithMissingScope and ProtectedTool_WithMultipleMissingScopes pass. |
| 3 | A tool without [McpAuthorize] is accessible without any token | VERIFIED | McpAuthorizationFilter.cs L45: early return when `mcpAuthorize is null`. PublicTool_WithoutToken_DelegatesToNext passes. |
| 4 | Inside a protected tool, IMcpAuthContext exposes Subject, Scopes, Email, PreferredUsername, RealmRoles, Claims | VERIFIED | McpOAuth2ServiceCollectionExtensions.cs L38-46: AddHttpContextAccessor registered; scoped factory reads `accessor.HttpContext?.Items["McpAuthContext"] as IMcpAuthContext`. DiRegistrationTests.AddMcpOAuth2_IMcpAuthContext_ReadsHydratedClaimsFromHttpContextItems asserts Subject="user-42" and Email populated. |
| 5 | IMcpAuthContext.HasScope("x") returns true when scope x is present | VERIFIED | McpAuthContext.cs HasScope uses OrdinalIgnoreCase Contains. 14 McpAuthContextTests cover this. |
| 6 | A public tool receiving a valid token has IMcpAuthContext hydrated with claims | VERIFIED | Filter L40-42 runs unconditionally; DI factory reads from Items; same bridge applies. DiRegistrationTests fallback test confirms no-crash when Items empty. |
| 7 | If Audience is not configured, auto-DCR registers a client at startup | VERIFIED | DcrHostedService.cs L44-49: skips only when Audience is set. L52-82: performs discovery, registers, persists. 6 DcrHostedServiceTests pass. |
| 8 | The registered client_id is persisted to a local JSON file for reuse across restarts | VERIFIED | DcrPersistence.cs: saves to mcp-oauth-client.json. DcrHostedService.cs L56: loads on restart. 7 DcrPersistenceTests pass. |
| 9 | If Audience is configured manually, DCR is skipped entirely | VERIFIED | DcrHostedService.cs L45-49: early return when Audience is set. DiRegistrationTests.AddMcpOAuth2_WithAudience_DoesNotRegisterDcrHostedService passes. |

**Score: 9/9 truths verified**

---

## Gap Closure — Plan 03-04

### What Was Broken (Previous Verification)

The scoped `IMcpAuthContext` DI factory registered in `AddMcpOAuth2()` always returned `new McpAuthContext(null)` — an unauthenticated empty context. It ignored the per-request `McpAuthContext` that `McpAuthorizationFilter` correctly stored in `HttpContext.Items["McpAuthContext"]`. Any tool receiving `IMcpAuthContext` via DI parameter injection got empty claims regardless of the Bearer token.

### How It Was Fixed

Two changes in `src/McpAuth/DependencyInjection/McpOAuth2ServiceCollectionExtensions.cs` (commit d6cb8d2):

1. `services.AddHttpContextAccessor()` added at line 38.
2. Scoped factory at lines 41-46 replaced with:
   ```csharp
   services.AddScoped<IMcpAuthContext>(sp =>
   {
       var accessor = sp.GetRequiredService<IHttpContextAccessor>();
       return accessor.HttpContext?.Items["McpAuthContext"] as IMcpAuthContext
           ?? new McpAuthContext(null);
   });
   ```

### Verification of the Fix

| Check | Result |
|-------|--------|
| `AddHttpContextAccessor` present in extensions file (line 38) | CONFIRMED |
| `Items["McpAuthContext"]` read in scoped factory (line 44) | CONFIRMED |
| Old single-line `sp => new McpAuthContext(null)` form removed | CONFIRMED — grep returns no match |
| `DiRegistrationTests.AddMcpOAuth2_IMcpAuthContext_ReadsHydratedClaimsFromHttpContextItems` | PASSES — Subject="user-42", Email="test@example.com" |
| `DiRegistrationTests.AddMcpOAuth2_IMcpAuthContext_FallsBackToUnauthenticatedWhenNoItems` | PASSES — IsAuthenticated=false, Subject=null |
| `DiRegistrationTests.AddMcpOAuth2_RegistersIHttpContextAccessor` | PASSES |

---

## Required Artifacts

### Plan 03-01 Artifacts

| Artifact | Expected | Status | Details |
|----------|----------|--------|---------|
| `src/McpAuth/Authorization/McpAuthorizeAttribute.cs` | [McpAuthorize] attribute with Scopes property | VERIFIED | Exists; `public string[] Scopes { get; set; } = []` |
| `src/McpAuth/Authorization/IMcpAuthContext.cs` | Interface for tool-accessible auth context | VERIFIED | All 8 members present |
| `src/McpAuth/Authorization/McpAuthContext.cs` | Implementation hydrated from ClaimsPrincipal | VERIFIED | `internal class McpAuthContext : IMcpAuthContext` |
| `src/McpAuth/Authorization/McpAuthorizationFilter.cs` | CallToolFilter factory for enforcement | VERIFIED | Returns `McpRequestFilter<CallToolRequestParams, CallToolResult>` |
| `tests/McpAuth.Tests/Authorization/McpAuthorizeFilterTests.cs` | Unit tests for filter enforcement | VERIFIED | 227 lines, 8 test methods |
| `tests/McpAuth.Tests/Authorization/MccAuthContextTests.cs` | Unit tests for IMcpAuthContext hydration | VERIFIED | 150 lines, 14 test methods |

### Plan 03-02 Artifacts

| Artifact | Expected | Status | Details |
|----------|----------|--------|---------|
| `src/McpAuth/Dcr/DcrClient.cs` | HTTP client for RFC 7591 registration | VERIFIED | Sends correct JSON body |
| `src/McpAuth/Dcr/DcrPersistence.cs` | JSON file read/write for client_id persistence | VERIFIED | FileName="mcp-oauth-client.json" |
| `src/McpAuth/Dcr/DcrHostedService.cs` | IHostedService that runs DCR before first request | VERIFIED | `internal class DcrHostedService : IHostedService` |
| `src/McpAuth/Dcr/DcrResponse.cs` | DTO for DCR response deserialization | VERIFIED | [JsonPropertyName] on all fields |
| `tests/McpAuth.Tests/Dcr/DcrPersistenceTests.cs` | Unit tests for JSON persistence | VERIFIED | 119 lines, 7 test methods |
| `tests/McpAuth.Tests/Dcr/DcrClientTests.cs` | Unit tests for DCR HTTP client | VERIFIED | 147 lines, 4 test methods |

### Plan 03-03 Artifacts

| Artifact | Expected | Status | Details |
|----------|----------|--------|---------|
| `src/McpAuth/McpAuthOptions.cs` | Validate() no longer throws on null Audience | VERIFIED | `string? Audience` (nullable) |
| `src/McpAuth/DependencyInjection/McpOAuth2ServiceCollectionExtensions.cs` | Registers DCR services, IMcpAuthContext, options singleton | VERIFIED | AddHttpContextAccessor + IHttpContextAccessor bridge |
| `src/DiceServer/Program.cs` | MCP server with per-tool auth | VERIFIED | WithRequestFilters wiring present |
| `tests/McpAuth.Tests/Authorization/MixedToolAuthTests.cs` | Integration tests for mixed tool auth | VERIFIED | 57 lines, 3 test methods |
| `docs/dcr-fallback.md` | DCR-04 manual registration documentation | VERIFIED | Covers appsettings.json, code options, Keycloak steps |

### Plan 03-04 Artifacts

| Artifact | Expected | Status | Details |
|----------|----------|--------|---------|
| `src/McpAuth/DependencyInjection/McpOAuth2ServiceCollectionExtensions.cs` | Scoped IMcpAuthContext factory reads from HttpContext.Items | VERIFIED | Lines 38-46: AddHttpContextAccessor + IHttpContextAccessor bridge reading Items["McpAuthContext"] |
| `tests/McpAuth.Tests/DiRegistrationTests.cs` | Tests proving DI-resolved IMcpAuthContext reads hydrated claims | VERIFIED | 3 new tests: RegistersIHttpContextAccessor, ReadsHydratedClaimsFromHttpContextItems, FallsBackToUnauthenticatedWhenNoItems |

---

## Key Link Verification

| From | To | Via | Status | Details |
|------|----|-----|--------|---------|
| `McpAuthorizationFilter.cs` | `McpAuthorizeAttribute.cs` | `OfType<McpAuthorizeAttribute>()` on Metadata | WIRED | L35-37 reads attribute via reflection |
| `MccAuthorizationFilter.cs` | `McpAuthContext.cs` | `new McpAuthContext(context.User)` | WIRED | L40 hydrates from ClaimsPrincipal |
| `McpOAuth2ServiceCollectionExtensions.cs` | `IHttpContextAccessor` | `services.AddHttpContextAccessor()` | WIRED | Line 38 |
| `McpOAuth2ServiceCollectionExtensions.cs scoped factory` | `HttpContext.Items["McpAuthContext"]` | `IHttpContextAccessor` resolution inside AddScoped lambda | WIRED | Lines 43-45: `accessor.HttpContext?.Items["McpAuthContext"] as IMcpAuthContext` |
| `DcrHostedService.cs` | `DcrClient.cs` | calls RegisterAsync | WIRED | L74: `await _dcrClient.RegisterAsync(...)` |
| `DcrHostedService.cs` | `DcrPersistence.cs` | reads/writes persisted client_id | WIRED | L52: LoadAsync, L78: SaveAsync |
| `DcrHostedService.cs` | `McpAuthOptions.cs` | sets Audience from DCR result | WIRED | L56/L81: `_options.Audience = ...` |
| `McpOAuth2ServiceCollectionExtensions.cs` | `DcrHostedService.cs` | registers as IHostedService | WIRED | L54: `services.AddHostedService<DcrHostedService>()` |
| `McpOAuth2ServiceCollectionExtensions.cs` | `DcrPersistence.cs` | registers as singleton | WIRED | L51-52 |
| `McpOAuth2ServiceCollectionExtensions.cs` | `DcrClient.cs` | registers via AddHttpClient | WIRED | L53: `services.AddHttpClient<DcrClient>()` |
| `DiceServer/Program.cs` | `McpAuthorizationFilter.cs` | WithRequestFilters wiring | WIRED | `.WithRequestFilters(filters => { filters.AddCallToolFilter(McpAuthorizationFilter.Create()); })` |

---

## Requirements Coverage

| Requirement | Source Plan | Description | Status | Evidence |
|-------------|------------|-------------|--------|----------|
| AUTH-01 | 03-01, 03-03 | [McpAuthorize] attribute for marking individual tools as protected | SATISFIED | McpAuthorizeAttribute.cs exists with Scopes property |
| AUTH-02 | 03-01, 03-03 | [McpAuthorize] accepts Scope parameter | SATISFIED | `public string[] Scopes { get; set; } = []` |
| AUTH-03 | 03-01, 03-03 | Same server can have public and protected tools simultaneously | SATISFIED | Filter only enforces when [McpAuthorize] found; MixedToolAuthTests confirms |
| AUTH-04 | 03-01, 03-03 | Tool without [McpAuthorize] is public — accessible without token | SATISFIED | Filter delegates to next when mcpAuthorize is null |
| AUTH-05 | 03-01, 03-03 | Protected tool called without valid token returns MCP error | SATISFIED | Filter returns IsError=true "Authentication required" at MCP level |
| AUTH-06 | 03-01, 03-03, 03-04 | Library exposes IMcpAuthContext for tool code to access token claims | SATISFIED | DI factory reads from HttpContext.Items["McpAuthContext"] via IHttpContextAccessor; DiRegistrationTests proves Subject/Email flow through |
| DCR-02 | 03-02, 03-03 | Library auto-registers client via DCR at startup | SATISFIED | DcrHostedService performs RFC 7591 POST when Audience is null |
| DCR-03 | 03-02, 03-03 | client_id persisted for reuse across restarts | SATISFIED | DcrPersistence reads/writes mcp-oauth-client.json |
| DCR-04 | 03-03 | Strategy documented if DCR not available | SATISFIED | docs/dcr-fallback.md covers manual configuration |

All 9 Phase 3 requirements are SATISFIED.

---

## Test Suite Summary

| Suite | Tests | Result |
|-------|-------|--------|
| Full McpAuth.Tests | 72 | 0 failures |
| Phase 3 tagged (Category=Phase3) | 51 | 0 failures |
| DiRegistrationTests | 14 | 0 failures |
| McpAuthorizeFilterTests | 8 | 0 failures |
| McpAuthContextTests | 14 | 0 failures |

---

## Anti-Patterns Found

None. No TODO/FIXME/PLACEHOLDER comments. No return null stubs. No empty implementations. Build: 0 errors, 1 pre-existing warning (CS1998 in DcrHostedServiceTests.cs — async method without await, non-blocking).

---

## Human Verification Required

### 1. IMcpAuthContext claims available inside tool body (end-to-end)

**Test:** Create a tool method `[McpTool, McpAuthorize] string WhoAmI(IMcpAuthContext ctx)` in DiceServer. Call it with a valid JWT from Keycloak. Check if `ctx.Subject` is populated.
**Expected:** `ctx.Subject` returns the sub claim from the token. `ctx.Scopes` and `ctx.Email` similarly populated.
**Why human:** Requires running the server with a real or mocked Keycloak JWT to confirm the MCP SDK wires tool parameter injection through the same DI scope that reads HttpContext.Items. The unit tests confirm the factory is correct; the end-to-end test confirms the MCP SDK's tool dispatch uses the same scope.

---

_Verified: 2026-03-22T09:10:00Z_
_Verifier: Claude (gsd-verifier)_
_Re-verification: after plan 03-04 gap closure_
