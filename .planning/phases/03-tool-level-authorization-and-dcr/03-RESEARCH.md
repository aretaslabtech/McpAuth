# Phase 3: Tool-Level Authorization and DCR Implementation - Research

**Researched:** 2026-03-22
**Domain:** MCP SDK tool filters, per-tool authorization, Dynamic Client Registration (RFC 7591)
**Confidence:** HIGH

## Summary

Phase 3 has two distinct workstreams: (1) per-tool authorization via `[McpAuthorize]` attribute with scope enforcement and `IMcpAuthContext`, and (2) automatic DCR against Keycloak with client_id persistence.

The critical discovery is that the MCP C# SDK v1.1.0 already ships `AddAuthorizationFilters()` in `ModelContextProtocol.AspNetCore`, which adds built-in support for `[Microsoft.AspNetCore.Authorization.AuthorizeAttribute]` and `[AllowAnonymousAttribute]` on tool methods. This means the SDK handles the authorization check pipeline natively -- the `[McpAuthorize]` attribute from the CONTEXT.md decisions should be built on top of this infrastructure rather than reimplementing it from scratch.

The SDK's `RequestContext<T>` exposes `.User` (ClaimsPrincipal), `.Services` (IServiceProvider), and `.MatchedPrimitive` (the tool being called with its metadata). Tool method parameters can be DI-injected: `IServiceProvider`, `McpServer`, `CancellationToken`, and any service registered in DI are automatically resolved from the request's `IServiceProvider`. This means `IMcpAuthContext` can be injected as a tool parameter if registered as a scoped DI service.

**Primary recommendation:** Use the SDK's `AddAuthorizationFilters()` + `AddCallToolFilter()` as the enforcement backbone. Build `[McpAuthorize]` as a custom attribute that piggybacks on the SDK's `AuthorizeAttribute` + a custom `IAuthorizationRequirement` for scope checks. Implement `IMcpAuthContext` as a scoped service hydrated from `ClaimsPrincipal` in a `JwtBearerEvents.OnTokenValidated` hook. For DCR, use `IHostedService` to POST to Keycloak's registration endpoint at startup and persist to a local JSON file.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- **D-01:** Enforcement occurs within the MCP SDK (tool filter/interceptor), not in HTTP middleware. The error can be formed as a well-defined MCP error.
- **D-02:** The attribute accepts multiple scopes: `[McpAuthorize(Scopes = ["dice:roll", "subscriber"])]`. Single scope also valid as shorthand.
- **D-03:** Default behavior without attribute is public -- a tool without `[McpAuthorize]` is accessible without token.
- **D-04:** When token is valid but missing required scope, reject with error and log which scope was missing for debugging.
- **D-05:** `IMcpAuthContext` exposes: `Subject` (sub), `Scopes` (list), `Email`, `PreferredUsername`, `RealmRoles` (Keycloak realm roles), and `Claims` (raw collection).
- **D-06:** Tool code accesses `IMcpAuthContext` as a method parameter injected by the SDK.
- **D-07:** If a public tool receives a call with a valid token, `IMcpAuthContext` is available and hydrated. If no token, it is null (or empty context).
- **D-08:** `IMcpAuthContext` exposes `HasScope(string scope)` helper method.
- **D-09:** DCR client_id persisted in a local JSON file alongside the server binary.
- **D-10:** If file doesn't exist at startup (first run or deleted), library executes DCR automatically and saves result. If DCR fails, startup blocks with exception.
- **D-11:** If `Audience` is configured manually in `McpAuthOptions`, it takes priority -- DCR-persisted client_id does not overwrite it.
- **D-12:** DCR activates automatically if `Audience` is not configured. No explicit developer call needed. If `Audience` is configured, DCR is skipped.
- **D-13:** Error follows standard MCP format -- JSON-RPC `{"error": {"code": -32001, "message": "..."}}` (or appropriate MCP Unauthorized code).
- **D-14:** HTTP response includes `WWW-Authenticate: Bearer resource_metadata="..."` header per RFC 9728.
- **D-15:** Error messages distinguish three cases: "no token", "invalid/expired token", "insufficient scope". No generic message.
- **D-16:** Auth errors logged only with debug flag active, not at Warning level in production.

### Claude's Discretion
- JSON persistence filename for DCR
- Exact JSON-RPC error code for auth errors (within MCP standard range)
- How `IMcpAuthContext` injection is implemented (via AddCallToolFilter or DI)
- Representation of `IMcpAuthContext` when no token is present in public tools (null vs empty object)
- Namespace of `[McpAuthorize]` and `IMcpAuthContext` within `McpAuth`

### Deferred Ideas (OUT OF SCOPE)
- Subscription-based authorization (`[McpAuthorize(Scope = "subscriber")]`) with Stripe/Keycloak integration -- backlog v2
- Multi-tenant / multiple authorization servers -- backlog v2 (ADV-01)
- Health check for Keycloak connectivity -- backlog v2 (ADV-04)
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| AUTH-01 | Library provides `[McpAuthorize]` attribute to mark individual tools as protected | SDK's `AddAuthorizationFilters()` supports `[AuthorizeAttribute]` on tools natively; `[McpAuthorize]` can wrap this with scope semantics |
| AUTH-02 | `[McpAuthorize]` accepts `Scope` parameter for required scopes | Custom `IAuthorizationRequirement` + `IAuthorizationHandler` for scope validation against JWT claims |
| AUTH-03 | Server can have public and protected tools simultaneously | SDK's `AddAuthorizationFilters()` + `[AllowAnonymous]` default behavior supports mixed tools natively |
| AUTH-04 | Tool without `[McpAuthorize]` is public (accessible without token) | Requires removing `.RequireAuthorization()` from `MapMcp()` and using `[AllowAnonymous]` as default or custom filter logic |
| AUTH-05 | Protected tool without valid token returns standard MCP 401 error | `AddCallToolFilter` can intercept and return `CallToolResult` with `IsError = true`; SDK's auth filters already handle this |
| AUTH-06 | Library exposes `IMcpAuthContext` for tool code to access token claims | `IMcpAuthContext` as scoped DI service, hydrated from `ClaimsPrincipal` in `JwtBearerEvents.OnTokenValidated` or in a filter; injected as tool parameter via SDK DI |
| DCR-02 | Library auto-registers client via DCR on startup (Keycloak confirmed) | `IHostedService` POSTs to Keycloak's `registration_endpoint` with RFC 7591 payload; Keycloak returns `client_id` + `registration_access_token` |
| DCR-03 | Client_id persisted for reuse (not re-registered each startup) | JSON file persistence; check file existence before DCR; write after successful registration |
| DCR-04 | If DCR not supported or fails: documented alternative strategy | Keycloak confirmed working (Phase 01.1 spike); document manual `Audience` configuration as fallback |
</phase_requirements>

## Standard Stack

### Core (already installed)
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| ModelContextProtocol | 1.1.0 | MCP protocol, tool registration, filters | Already in project. `AddCallToolFilter` and `RequestContext<T>.User` are the core APIs for this phase |
| ModelContextProtocol.AspNetCore | 1.1.0 | `AddAuthorizationFilters()`, HTTP transport | Already in project. Provides built-in `[Authorize]` support on MCP tools |
| Microsoft.AspNetCore.Authentication.JwtBearer | 9.0.0 | Token validation | Already in project. `JwtBearerEvents.OnTokenValidated` is the hydration point for `IMcpAuthContext` |

### No New Packages Required

All needed functionality is available through the existing SDK and ASP.NET Core packages. Specifically:
- `Microsoft.AspNetCore.Authorization` (part of `Microsoft.AspNetCore.App` framework reference) provides `AuthorizeAttribute`, `IAuthorizationRequirement`, `IAuthorizationHandler`, `IAuthorizationPolicyProvider`
- `System.Net.Http` (built-in) provides `HttpClient` for DCR HTTP calls
- `System.Text.Json` (built-in) provides JSON serialization for DCR persistence

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| Custom `AddCallToolFilter` for auth | SDK's `AddAuthorizationFilters()` alone | `AddAuthorizationFilters()` supports `[Authorize]` but not custom scope semantics like `[McpAuthorize(Scopes = [...])]` -- need both |
| `IHostedService` for DCR | Inline in `AddMcpOAuth2()` during DI setup | DI setup is synchronous; DCR requires async HTTP calls. `IHostedService` runs async before first request |
| JSON file for client_id persistence | `IConfiguration` / environment variable | JSON file is simpler for automatic DCR, doesn't require external config changes |

## Architecture Patterns

### Recommended Project Structure Changes
```
src/McpAuth/
  Authorization/
    McpAuthorizeAttribute.cs      # Custom attribute wrapping AuthorizeAttribute
    McpScopeRequirement.cs        # IAuthorizationRequirement for scope checks
    McpScopeHandler.cs            # IAuthorizationHandler evaluating scope claims
    McpAuthContext.cs             # IMcpAuthContext implementation
    IMcpAuthContext.cs            # Interface for tool-accessible auth context
    McpAuthorizationFilterExtensions.cs  # Extension to wire AddCallToolFilter for auth
  Dcr/
    DcrClient.cs                  # HTTP client for RFC 7591 registration
    DcrOptions.cs                 # Options for DCR (endpoint, client metadata)
    DcrPersistence.cs             # JSON file read/write for client_id
    DcrHostedService.cs           # IHostedService that runs DCR at startup
  DependencyInjection/
    McpOAuth2ServiceCollectionExtensions.cs  # (existing, extended)
    McpOAuth2EndpointRouteBuilderExtensions.cs  # (existing)
  McpAuthOptions.cs               # (existing, Audience becomes optional)
```

### Pattern 1: Authorization via AddCallToolFilter + AddAuthorizationFilters
**What:** The SDK's `AddAuthorizationFilters()` enables `[Authorize]` on tools. A custom `AddCallToolFilter` hydrates `IMcpAuthContext` and performs scope-level checks when `[McpAuthorize]` is present.
**When to use:** Always -- this is the core enforcement mechanism.
**Example:**
```csharp
// Source: MCP C# SDK v1.1.0 official docs (filters.html)
// AddAuthorizationFilters() wires [Authorize]/[AllowAnonymous] support
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .AddAuthorizationFilters()  // enables [Authorize] on tools
    .WithRequestFilters(filters =>
    {
        filters.AddCallToolFilter(next => async (context, cancellationToken) =>
        {
            // context.User is the ClaimsPrincipal from JWT
            // context.MatchedPrimitive has tool metadata (attributes)
            // context.Services is the request IServiceProvider
            return await next(context, cancellationToken);
        });
    })
    .WithTools<DiceTools>();
```

### Pattern 2: IMcpAuthContext as DI-injected Tool Parameter
**What:** Register `IMcpAuthContext` as a scoped service. The MCP SDK auto-injects DI-resolvable parameters into tool methods.
**When to use:** When tool code needs to access caller identity.
**Example:**
```csharp
// Source: MCP C# SDK v1.1.0 McpServerToolAttribute docs
// "Any parameter that can be satisfied by IServiceProvider
//  will be resolved from IServiceProvider rather than from
//  the argument collection"

[McpServerToolType]
public class DiceTools
{
    [McpServerTool, McpAuthorize(Scopes = ["dice:roll"])]
    public static string RollXdY(int x, int y, IMcpAuthContext? authContext)
    {
        // authContext is injected by DI, not from client args
        var user = authContext?.Subject;
        // ... tool logic
    }
}
```

### Pattern 3: DCR at Startup via IHostedService
**What:** An `IHostedService` checks for persisted client_id, and if absent, performs RFC 7591 DCR against Keycloak, persists the result, and sets `McpAuthOptions.Audience`.
**When to use:** When `McpAuthOptions.Audience` is not configured by the developer.
**Example:**
```csharp
// DCR request body per RFC 7591 / Keycloak spike evidence
// POST {registration_endpoint}
// Content-Type: application/json
{
    "client_name": "MCP Server - {assembly name}",
    "redirect_uris": ["{ServerUrl}/callback"],
    "grant_types": ["authorization_code"],
    "response_types": ["code"],
    "token_endpoint_auth_method": "none"
}

// Response (HTTP 201) from Keycloak:
{
    "client_id": "f2feca3d-7ca6-4e10-8c24-77c34948b340",
    "client_name": "MCP Dice Server",
    "redirect_uris": ["http://localhost:3000/callback"],
    "registration_access_token": "eyJhbGci..."
}
```

### Pattern 4: McpAuthOptions.Audience Becomes Optional
**What:** `McpAuthOptions.Validate()` no longer throws if `Audience` is null. Instead, absence of `Audience` triggers DCR at startup. The `Audience` is set from the DCR result (`client_id`) or from the persisted file.
**When to use:** This is the behavioral change that enables D-11/D-12.

### Anti-Patterns to Avoid
- **HTTP middleware for tool auth:** Do NOT use `app.UseAuthorization()` policies or `RequireAuthorization()` on `MapMcp()` for per-tool checks. The MCP transport multiplexes multiple tool calls over a single HTTP connection -- HTTP-level auth is all-or-nothing. Tool-level auth MUST happen in the SDK's filter pipeline.
- **Synchronous DCR in DI setup:** The `AddMcpOAuth2()` method runs synchronously during service registration. DCR requires async HTTP. Use `IHostedService` instead.
- **Global `RequireAuthorization()` on `MapMcp()`:** The current `Program.cs` has `app.MapMcp().RequireAuthorization()` which blocks ALL unauthenticated requests including public tools. This MUST be removed. Authentication middleware should still run (to populate `HttpContext.User` when a token is present) but authorization should not be enforced at the HTTP level.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Tool-level authorization filter | Custom JSON-RPC message parser | SDK's `AddCallToolFilter` + `AddAuthorizationFilters()` | SDK already has the pipeline, context.User, context.MatchedPrimitive |
| JWT claim extraction | Manual JWT parsing | `ClaimsPrincipal` from `RequestContext.User` | ASP.NET Core's JWT Bearer handler already validates and parses |
| OIDC discovery for DCR endpoint | Manual HTTP calls to `.well-known/openid-configuration` | `HttpClient` + JSON parse of discovery doc `registration_endpoint` | Simple HTTP GET, but don't hardcode the endpoint URL |
| Authorization policy evaluation | Custom if/else chains | ASP.NET Core `IAuthorizationService` + `IAuthorizationHandler` | Standard pattern, integrates with SDK's `AddAuthorizationFilters()` |

**Key insight:** The MCP C# SDK v1.1.0 already solved the hardest problem (tool-level auth dispatch via filters). The library's job is to provide a developer-friendly attribute (`[McpAuthorize]`) and context (`IMcpAuthContext`) that maps to the SDK's built-in primitives.

## Common Pitfalls

### Pitfall 1: RequireAuthorization() Blocks Public Tools
**What goes wrong:** `app.MapMcp().RequireAuthorization()` rejects ALL unauthenticated requests at the HTTP level, preventing public tools from working.
**Why it happens:** Phase 2 wired this as a placeholder for "everything is protected." Phase 3 needs per-tool granularity.
**How to avoid:** Remove `.RequireAuthorization()` from `MapMcp()`. Keep `app.UseAuthentication()` and `app.UseAuthorization()` middleware so that `HttpContext.User` is populated when a token is present, but let the SDK's `AddCallToolFilter` handle per-tool enforcement.
**Warning signs:** Public tool calls return 401 even without `[McpAuthorize]`.

### Pitfall 2: ClaimsPrincipal Not Available in Tool Filter
**What goes wrong:** `context.User` is null inside `AddCallToolFilter` even when a valid Bearer token was sent.
**Why it happens:** Authentication middleware didn't run, or the HTTP transport doesn't propagate `HttpContext.User` to `RequestContext.User`.
**How to avoid:** Ensure `app.UseAuthentication()` runs before `app.MapMcp()`. The `AddAuthorizationFilters()` relies on this. Verify by logging `context.User?.Identity?.IsAuthenticated` in the filter.
**Warning signs:** `context.User` is always null or anonymous.

### Pitfall 3: Keycloak realm_access.roles Nested in JWT
**What goes wrong:** `IMcpAuthContext.RealmRoles` is empty even though the user has roles in Keycloak.
**Why it happens:** Keycloak stores realm roles in the `realm_access` claim as a nested JSON object: `{"realm_access": {"roles": ["subscriber", "admin"]}}`. Standard `ClaimsPrincipal` doesn't auto-flatten this.
**How to avoid:** In the `IMcpAuthContext` hydration logic, explicitly parse the `realm_access` claim as JSON and extract the `roles` array.
**Warning signs:** `Claims` collection has `realm_access` as a single string claim but `RealmRoles` list is empty.

### Pitfall 4: DCR Timing -- IHostedService vs First Request
**What goes wrong:** The server starts accepting requests before DCR completes, and JWT validation fails because `Audience` is not yet set.
**Why it happens:** `IHostedService.StartAsync` runs before the server starts listening, but if DCR is slow, there's a race.
**How to avoid:** Use `IHostedService` (not `BackgroundService`) -- its `StartAsync` completes before Kestrel starts accepting connections. If DCR fails, throw to block startup (D-10).
**Warning signs:** Intermittent 401s on first requests after server start.

### Pitfall 5: Token Optional but Authentication Middleware Rejects
**What goes wrong:** Requests without a Bearer token get 401 from the JWT Bearer handler before reaching the tool filter.
**Why it happens:** `DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme` causes authentication to fail on missing tokens.
**How to avoid:** Configure `JwtBearerOptions.Events.OnChallenge` to suppress the 401 for MCP requests. Or better: ensure `MapMcp()` does NOT have `RequireAuthorization()`, so authentication runs but authorization doesn't reject. The JWT Bearer handler sets `context.User` to an anonymous principal when no token is present -- this is fine for public tools.
**Warning signs:** All requests without Bearer token get 401, even to public tools.

### Pitfall 6: McpAuthOptions.Validate() Throws on Missing Audience
**What goes wrong:** The existing `Validate()` method throws `InvalidOperationException` if `Audience` is null. But with DCR, `Audience` is intentionally null at DI registration time.
**Why it happens:** Phase 2 made `Audience` mandatory. Phase 3 makes it optional (filled by DCR).
**How to avoid:** Change `Validate()` to not require `Audience` when DCR is enabled. Add a new validation that runs after DCR completes.
**Warning signs:** App crashes on startup when `Audience` is omitted from config.

## Code Examples

### McpAuthorize Attribute Definition
```csharp
// Source: Architecture recommendation based on SDK API
namespace McpAuth.Authorization;

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public class McpAuthorizeAttribute : Attribute
{
    /// <summary>
    /// Required scopes. All listed scopes must be present in the token.
    /// </summary>
    public string[] Scopes { get; set; } = [];
}
```

### IMcpAuthContext Interface
```csharp
// Source: CONTEXT.md D-05, D-06, D-07, D-08
namespace McpAuth.Authorization;

public interface IMcpAuthContext
{
    string? Subject { get; }
    IReadOnlyList<string> Scopes { get; }
    string? Email { get; }
    string? PreferredUsername { get; }
    IReadOnlyList<string> RealmRoles { get; }
    IEnumerable<System.Security.Claims.Claim> Claims { get; }
    bool IsAuthenticated { get; }
    bool HasScope(string scope);
}
```

### CallToolFilter for McpAuthorize Enforcement
```csharp
// Source: SDK filters docs + architecture recommendation
// This filter checks [McpAuthorize] attributes on the matched tool
filters.AddCallToolFilter(next => async (context, cancellationToken) =>
{
    var primitive = context.MatchedPrimitive;
    var mcpAuthorize = primitive?.Metadata
        ?.OfType<McpAuthorizeAttribute>()
        .FirstOrDefault();

    if (mcpAuthorize is not null)
    {
        // Check authentication
        if (context.User?.Identity?.IsAuthenticated != true)
        {
            return new CallToolResult
            {
                Content = [new TextContentBlock { Text = "Authentication required" }],
                IsError = true
            };
        }

        // Check scopes
        if (mcpAuthorize.Scopes.Length > 0)
        {
            var userScopes = context.User.FindFirst("scope")?.Value?.Split(' ') ?? [];
            var missing = mcpAuthorize.Scopes.Except(userScopes).ToList();
            if (missing.Count > 0)
            {
                // D-04: log which scope was missing
                return new CallToolResult
                {
                    Content = [new TextContentBlock { Text = $"Insufficient scope. Missing: {string.Join(", ", missing)}" }],
                    IsError = true
                };
            }
        }
    }

    // Hydrate IMcpAuthContext for DI
    // ...

    return await next(context, cancellationToken);
});
```

### DCR Request to Keycloak
```csharp
// Source: docs/spikes/dcr-alternatives-spike.md (verified HTTP 201)
var registrationEndpoint = discoveryDoc.RegistrationEndpoint;
var dcrRequest = new
{
    client_name = $"MCP Server - {assemblyName}",
    redirect_uris = new[] { $"{serverUrl}/callback" },
    grant_types = new[] { "authorization_code" },
    response_types = new[] { "code" },
    token_endpoint_auth_method = "none"
};

var response = await httpClient.PostAsJsonAsync(registrationEndpoint, dcrRequest);
// HTTP 201 expected
var result = await response.Content.ReadFromJsonAsync<DcrResponse>();
// result.ClientId = "f2feca3d-..."
// result.RegistrationAccessToken = "eyJhbGci..."
```

### DCR Persistence File Format
```json
// Recommended: mcp-oauth-client.json
{
    "client_id": "f2feca3d-7ca6-4e10-8c24-77c34948b340",
    "client_name": "MCP Server - DiceServer",
    "registration_access_token": "eyJhbGci...",
    "registered_at": "2026-03-22T10:00:00Z",
    "auth_server_url": "https://auth.aretaslab.tech/realms/mcp-dice"
}
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| `MapMcp().RequireAuthorization()` (all-or-nothing HTTP auth) | `AddAuthorizationFilters()` + `AddCallToolFilter()` (per-tool) | MCP C# SDK v1.0.0 (Feb 2025) | Per-tool auth is now a first-class SDK feature |
| Custom `IToolFilter` interface (hypothesized) | `WithRequestFilters(f => f.AddCallToolFilter(...))` | MCP C# SDK v1.0.0 | No custom interface needed; SDK provides filter pipeline |
| `AddCallToolFilter` as standalone method (deprecated MCP9002) | `WithRequestFilters(f => f.AddCallToolFilter(...))` | Recent SDK releases | Use `WithRequestFilters` builder pattern |

**Critical insight for D-01:** The CONTEXT.md says enforcement occurs "within the MCP SDK (tool filter/interceptor)." The SDK's `AddCallToolFilter` is exactly this mechanism. The filter runs INSIDE the MCP session, after JSON-RPC dispatch but before tool execution. It has access to the tool's metadata (attributes) via `context.MatchedPrimitive` and the user's identity via `context.User`.

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xUnit 2.9.2 |
| Config file | `tests/McpAuth.Tests/McpAuth.Tests.csproj` (implicit xUnit config) |
| Quick run command | `dotnet test tests/McpAuth.Tests --filter "Category!=Integration" -v q` |
| Full suite command | `dotnet test tests/McpAuth.Tests -v q` |

### Phase Requirements to Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| AUTH-01 | Tool with `[McpAuthorize]` requires valid token | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~McpAuthorizeFilter" -x` | Wave 0 |
| AUTH-02 | `[McpAuthorize(Scopes = [...])]` rejects missing scopes | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~ScopeEnforcement" -x` | Wave 0 |
| AUTH-03 | Public + protected tools coexist | integration | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~MixedToolAuth" -x` | Wave 0 |
| AUTH-04 | Tool without attribute is public | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~PublicToolAccess" -x` | Wave 0 |
| AUTH-05 | Protected tool without token returns MCP error | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~UnauthorizedError" -x` | Wave 0 |
| AUTH-06 | `IMcpAuthContext` exposes claims in tool method | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~AuthContextInjection" -x` | Wave 0 |
| DCR-02 | Auto-registers client at startup | integration | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~DcrAutoRegister" -x` | Wave 0 |
| DCR-03 | Client_id persisted and reused | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~DcrPersistence" -x` | Wave 0 |
| DCR-04 | Fallback documented when DCR fails | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~DcrFallback" -x` | Wave 0 |

### Sampling Rate
- **Per task commit:** `dotnet test tests/McpAuth.Tests -v q`
- **Per wave merge:** `dotnet test tests/McpAuth.Tests -v q`
- **Phase gate:** Full suite green before `/gsd:verify-work`

### Wave 0 Gaps
- [ ] `tests/McpAuth.Tests/Authorization/McpAuthorizeFilterTests.cs` -- covers AUTH-01, AUTH-02, AUTH-04, AUTH-05
- [ ] `tests/McpAuth.Tests/Authorization/McpAuthContextTests.cs` -- covers AUTH-06, D-05, D-07, D-08
- [ ] `tests/McpAuth.Tests/Authorization/MixedToolAuthTests.cs` -- covers AUTH-03
- [ ] `tests/McpAuth.Tests/Dcr/DcrClientTests.cs` -- covers DCR-02
- [ ] `tests/McpAuth.Tests/Dcr/DcrPersistenceTests.cs` -- covers DCR-03, DCR-04

## Open Questions

1. **How does `context.MatchedPrimitive.Metadata` expose custom attributes?**
   - What we know: The SDK docs say `Metadata` "contains attributes from the associated MethodInfo and declaring class." The `AIFunctionMcpServerTool.CreateMetadata` method reads attributes from the method. `MatchedPrimitive` is of type `IMcpServerPrimitive` which has a `Metadata` property.
   - What's unclear: Whether custom attributes (not just `[Authorize]`) are included in `Metadata`. The `Metadata` property returns `IReadOnlyList<object>` based on reflection attributes.
   - Recommendation: HIGH confidence this works -- the SDK uses reflection to collect ALL attributes from the method, not just SDK-specific ones. Verify in implementation with a unit test.

2. **Does `context.User` propagate from `HttpContext.User` automatically?**
   - What we know: `AddAuthorizationFilters()` uses `ClaimsPrincipal` from the request context. The ASP.NET Core integration sets `RequestContext.User` from `HttpContext.User`.
   - What's unclear: Whether it works when `RequireAuthorization()` is NOT on the endpoint (since we're removing it).
   - Recommendation: MEDIUM confidence. `UseAuthentication()` middleware sets `HttpContext.User` regardless of authorization. The SDK transport should pick it up. Verify early.

3. **Error format for MCP authorization errors**
   - What we know: D-13 says JSON-RPC error with code -32001 or appropriate MCP code. The SDK's `AddCallToolFilter` returns a `CallToolResult` with `IsError = true`, which is a successful JSON-RPC response with an error payload inside, NOT a JSON-RPC error.
   - What's unclear: Whether returning `CallToolResult { IsError = true }` from a filter satisfies D-13's requirement for a JSON-RPC error format. It may be that the SDK wraps this differently.
   - Recommendation: Use `CallToolResult { IsError = true }` for now -- this is what the SDK's own authorization examples show. If a true JSON-RPC error is needed, throw `McpException` (if available) from the filter. Verify by testing with an MCP client.

## Sources

### Primary (HIGH confidence)
- MCP C# SDK v1.1.0 NuGet packages (ModelContextProtocol, ModelContextProtocol.AspNetCore, ModelContextProtocol.Core) - XML docs and DLL analysis for `AddAuthorizationFilters()`, `AddCallToolFilter`, `RequestContext<T>`, `MatchedPrimitive`, `IMcpServerPrimitive`, DI parameter injection
- [MCP C# SDK Filters docs](https://csharp.sdk.modelcontextprotocol.io/concepts/filters.html) - `AddCallToolFilter` examples, `context.User`, `context.Services`, `context.MatchedPrimitive`
- `docs/spikes/dcr-alternatives-spike.md` - Keycloak DCR verified HTTP 201, request/response format
- `src/McpAuth/` existing codebase - Current architecture, DI patterns, McpAuthOptions

### Secondary (MEDIUM confidence)
- [MCP C# SDK releases](https://github.com/modelcontextprotocol/csharp-sdk/releases) - v1.0.0 and v1.1.0 release notes
- [Den Delimarsky blog: OAuth In MCP C# SDK](https://den.dev/blog/mcp-csharp-sdk-authorization/) - Server-side auth pattern confirmation
- [InfoQ: MCP C# SDK 1.0](https://www.infoq.com/news/2026/03/mcp-csharp-v1/) - `AddAuthorizationFilters()` supports `[Authorize]` on tools

### Tertiary (LOW confidence)
- WebSearch results mentioning `[Authorize]` attribute support on MCP tools -- confirmed by DLL string analysis but detailed behavior needs implementation verification

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH - all packages already in project, APIs verified in NuGet XML docs
- Architecture: HIGH - SDK filter pipeline verified in installed v1.1.0 binary, `AddAuthorizationFilters()` confirmed
- Pitfalls: HIGH - based on existing codebase analysis (RequireAuthorization removal) and Keycloak claim structure (realm_access)
- DCR: HIGH - Keycloak DCR verified with real HTTP in Phase 01.1 spike

**Research date:** 2026-03-22
**Valid until:** 2026-04-22 (stable SDK, no breaking changes expected)
