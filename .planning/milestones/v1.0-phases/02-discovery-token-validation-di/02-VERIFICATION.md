---
phase: 02-discovery-token-validation-di
verified: 2026-03-22T08:00:00Z
status: passed
score: 10/10 must-haves verified
re_verification: false
gaps: []
human_verification:
  - test: "Bearer token flow end-to-end"
    expected: "A real Keycloak-issued JWT is accepted by the MCP server and a tool response is returned"
    why_human: "Requires a live Keycloak instance and a registered OAuth2 client — cannot be verified programmatically in CI"
---

# Phase 02: Discovery, Token Validation, and DI Verification Report

**Phase Goal:** The library validates JWT tokens from Keycloak, exposes OAuth2 metadata endpoints, and provides a clean DI registration surface
**Verified:** 2026-03-22T08:00:00Z
**Status:** PASSED
**Re-verification:** No — initial verification

---

## Goal Achievement

### Observable Truths

| # | Truth | Status | Evidence |
|---|-------|--------|----------|
| 1 | `AddMcpOAuth2(options => ...)` registers JWT Bearer authentication, MCP challenge scheme, and authorization services in one call | VERIFIED | `McpOAuth2ServiceCollectionExtensions.cs` lines 31–101; `DiRegistrationTests.AddMcpOAuth2_RegistersAuthenticationServices` passes |
| 2 | `McpAuthOptions.Validate()` throws if AuthServerUrl or Audience is null/empty | VERIFIED | `McpAuthOptions.cs` lines 56–62; `DiRegistrationTests` — 3 tests for null/empty paths all pass |
| 3 | `TokenValidationParameters` validates iss, aud, exp, and signing key | VERIFIED | `McpOAuth2ServiceCollectionExtensions.cs` lines 42–47: `ValidateIssuer=true`, `ValidateAudience=true`, `ValidateLifetime=true`, `ValidateIssuerSigningKey=true` |
| 4 | Custom `AudienceValidator` rejects tokens that lack an `aud` claim entirely | VERIFIED | Lines 49–60 of `McpOAuth2ServiceCollectionExtensions.cs`; `TokenValidationParametersTests.AudienceValidator_RejectsTokenWithNoAudClaim` passes |
| 5 | `ClockSkew` is set to 1 minute by default, not .NET's 5-minute default | VERIFIED | `McpAuthOptions.cs` line 31: `= TimeSpan.FromMinutes(1)`; `TokenValidationParametersTests.ClockSkew_DefaultsToOneMinute` passes |
| 6 | JWT Bearer Authority is set to `AuthServerUrl` for automatic OIDC discovery (DISC-03) | VERIFIED | `McpOAuth2ServiceCollectionExtensions.cs` line 38: `jwtOptions.Authority = options.AuthServerUrl` |
| 7 | `GET /.well-known/oauth-protected-resource` returns JSON with `authorization_servers` containing the Keycloak URL | VERIFIED | `ProtectedResourceMetadataTests` — 4 tests pass including `GetPrm_ContainsAuthorizationServers` verifying `https://auth.aretaslab.tech/realms/mcp-dice` |
| 8 | `MapMcpOAuth2Metadata()` registers `UseAuthentication` + `UseAuthorization` middleware | VERIFIED | `McpOAuth2EndpointRouteBuilderExtensions.cs` lines 20–21; factory starts cleanly in integration tests |
| 9 | JWKS keys cache interval is configurable and delegated to `AutomaticRefreshInterval` (TOKEN-05) | VERIFIED | `McpOAuth2ServiceCollectionExtensions.cs` lines 64–67; `JwksCacheTests` — both tests pass |
| 10 | DiceServer `Program.cs` uses `AddMcpOAuth2()` and `MapMcpOAuth2Metadata()` as the complete auth setup | VERIFIED | `DiceServer/Program.cs` lines 5 and 20: both calls present, no manual auth configuration |

**Score:** 10/10 truths verified

---

### Required Artifacts

| Artifact | Expected | Status | Details |
|----------|----------|--------|---------|
| `src/McpAuth/McpAuthOptions.cs` | Configuration POCO with AuthServerUrl, Audience, ClockSkew, JwksCacheInterval, Validate() | VERIFIED | 64 lines, all required properties and Validate() method present |
| `src/McpAuth/IMcpOAuth2Builder.cs` | Fluent builder interface with `IServiceCollection Services { get; }` | VERIFIED | Interface with single Services property |
| `src/McpAuth/DependencyInjection/McpOAuth2Builder.cs` | Internal builder implementation | VERIFIED | `internal class McpOAuth2Builder : IMcpOAuth2Builder` with constructor |
| `src/McpAuth/DependencyInjection/McpOAuth2ServiceCollectionExtensions.cs` | `AddMcpOAuth2()` extension method | VERIFIED | 106 lines, full JWT Bearer + MCP auth + authorization wiring |
| `src/McpAuth/DependencyInjection/McpOAuth2EndpointRouteBuilderExtensions.cs` | `MapMcpOAuth2Metadata()` extension method on `WebApplication` | VERIFIED | 25 lines, `UseAuthentication()` + `UseAuthorization()` + fluent return |
| `src/DiceServer/Program.cs` | Demo server wired with AddMcpOAuth2 and MapMcpOAuth2Metadata | VERIFIED | 25 lines, all required calls present including `public partial class Program { }` |
| `tests/McpAuth.Tests/DiRegistrationTests.cs` | 6 unit tests for DI registration | VERIFIED | 100 lines, 6 tests, all pass |
| `tests/McpAuth.Tests/TokenValidationParametersTests.cs` | 7 unit tests for token validation parameters | VERIFIED | 126 lines, 7 tests, all pass |
| `tests/McpAuth.Tests/IntegrationTestBase.cs` | Shared WebApplicationFactory base class | VERIFIED | `abstract class IntegrationTestBase : IClassFixture<WebApplicationFactory<Program>>` |
| `tests/McpAuth.Tests/ProtectedResourceMetadataTests.cs` | 4 integration tests for PRM endpoint | VERIFIED | Tests 200 status, JSON content-type, authorization_servers array, resource field — all pass |
| `tests/McpAuth.Tests/JwksCacheTests.cs` | 2 unit tests for JWKS cache configuration | VERIFIED | Tests AutomaticRefreshInterval — both pass |
| `tests/McpAuth.Tests/MiddlewarePipelineTests.cs` | 2 tests for middleware pipeline and 401 enforcement | VERIFIED | Fluent return test + unauthenticated 401 test — both pass |

---

### Key Link Verification

| From | To | Via | Status | Details |
|------|----|-----|--------|---------|
| `McpOAuth2ServiceCollectionExtensions.cs` | `McpAuthOptions.cs` | `configureOptions(options)` then `options.Validate()` | WIRED | Line 28–29: `configureOptions(options); options.Validate();` |
| `McpOAuth2ServiceCollectionExtensions.cs` | `JwtBearerOptions` | `jwtOptions.Authority = options.AuthServerUrl` | WIRED | Line 38 confirmed |
| `DiceServer/Program.cs` | `McpOAuth2ServiceCollectionExtensions.cs` | `builder.Services.AddMcpOAuth2()` | WIRED | Line 5 confirmed |
| `DiceServer/Program.cs` | `McpOAuth2EndpointRouteBuilderExtensions.cs` | `app.MapMcpOAuth2Metadata()` | WIRED | Line 20 confirmed |
| `ProtectedResourceMetadataTests.cs` | `/.well-known/oauth-protected-resource` | HTTP GET via WebApplicationFactory | WIRED | Test `GetPrm_Returns200` makes real HTTP call and passes |

---

### Requirements Coverage

| Requirement | Source Plan | Description | Status | Evidence |
|-------------|-------------|-------------|--------|----------|
| DISC-01 | 02-02 | PRM endpoint exposed automatically when `MapMcpOAuth2Metadata()` is called | SATISFIED | `GetPrm_Returns200` integration test passes; MCP auth handler serves endpoint |
| DISC-02 | 02-02 | PRM endpoint includes `authorization_server` pointing to auth server | SATISFIED | `GetPrm_ContainsAuthorizationServers` passes — verifies Keycloak URL (requirement text still says "LogTo" but this is a superseded description; Keycloak replaced LogTo per project constraints documented in CLAUDE.md) |
| DISC-03 | 02-01 | Automatic OIDC metadata discovery from configured auth server URL | SATISFIED | `jwtOptions.Authority = options.AuthServerUrl` enables standard OIDC discovery |
| TOKEN-01 | 02-01 | JWT validated locally using JWKS (no introspection call) | SATISFIED | JWT Bearer handler with local validation via Authority; no token introspection code present |
| TOKEN-02 | 02-01 | Validates iss, aud, exp, and signing key | SATISFIED | All four `Validate*` flags set to true in `TokenValidationParameters` |
| TOKEN-03 | 02-01 | aud validation is mandatory and explicit (custom validator) | SATISFIED | Custom `AudienceValidator` delegate present; rejects null/empty — 3 tests confirm |
| TOKEN-04 | 02-01 | ClockSkew configured explicitly, not 5-minute default | SATISFIED | `TimeSpan.FromMinutes(1)` default; test confirms it |
| TOKEN-05 | 02-02 | JWKS keys cached and refreshed via `AutomaticRefreshInterval` | SATISFIED | `JwksCacheInterval` maps to `jwtOptions.AutomaticRefreshInterval`; `JwksCacheTests` confirms |
| DI-01 | 02-01 | Single `AddMcpOAuth2(options => ...)` call as DI entry point, returns `IMcpOAuth2Builder` | SATISFIED | Method signature confirmed; `DiRegistrationTests.AddMcpOAuth2_ReturnsIMcpOAuth2Builder` passes |
| DI-02 | 02-01 | Only AuthServerUrl and Audience are required; other options have defaults | SATISFIED | `McpAuthOptions.Validate()` checks only those two; all other properties have defaults |
| DI-03 | 02-02 | `MapMcpOAuth2Metadata()` on `WebApplication`, not a route group | SATISFIED | Extension is on `WebApplication` (not `IEndpointRouteBuilder`); called in `DiceServer/Program.cs` |

**All 11 requirements: SATISFIED.**

Note on DISC-02 text: REQUIREMENTS.md still reads "apuntando a LogTo" but LogTo was replaced by Keycloak before Phase 2 began (documented in CLAUDE.md constraints). The implementation correctly points to Keycloak (`auth.aretaslab.tech`). This is a stale description, not a gap.

---

### Anti-Patterns Found

| File | Line | Pattern | Severity | Impact |
|------|------|---------|----------|--------|
| `tests/McpAuth.Tests/IntegrationTestBase.cs` | 25–28 | `AddInMemoryCollection` config override is silently ineffective (documented: AddMcpOAuth2 eagerly consumes options at registration) | INFO | Integration tests assert against Program.cs default values instead of test overrides — intentional tradeoff accepted in 02-02 key-decisions |

No stub patterns, no placeholder returns, no TODO/FIXME blockers found in production code.

---

### Test Results

```
Passed! - Failed: 0, Passed: 21, Skipped: 0, Total: 21, Duration: 960 ms
```

Build: `0 Warning(s), 0 Error(s)` — solution builds for both `netstandard2.0` and `net9.0` targets.

---

### Human Verification Required

#### 1. Bearer Token Flow End-to-End

**Test:** Start DiceServer locally with a running Keycloak at `auth.aretaslab.tech/realms/mcp-dice`. Perform DCR to obtain a client, get an access token via client credentials, and send a POST to `http://localhost:3000/` with `Authorization: Bearer <token>`.
**Expected:** The MCP server returns a valid JSON-RPC response (not 401). The token is validated locally without any call to Keycloak's introspection endpoint.
**Why human:** Requires a live Keycloak instance with the `mcp-dice` realm and a registered client. The integration tests use `WebApplicationFactory` which skips the real OIDC discovery and JWKS fetch.

---

### Gaps Summary

No gaps. All must-haves from both plans (02-01 and 02-02) are verified in the codebase with evidence from actual source files and live test execution (21/21 passing).

---

_Verified: 2026-03-22T08:00:00Z_
_Verifier: Claude (gsd-verifier)_
