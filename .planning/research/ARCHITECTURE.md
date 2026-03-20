# Architecture Patterns

**Domain:** MCP OAuth2 reusable library in C# + demo dice server
**Researched:** 2026-03-20
**Confidence caveat:** Web search and fetch tools were unavailable. All findings are based on training data (MCP spec through 2025-03-26 revision, official C# SDK, OAuth2/OIDC standards). Flag items marked LOW confidence for phase-specific verification against live docs.

---

## MCP OAuth2 Flow: End-to-End

**Confidence: MEDIUM** (based on MCP spec 2025-03-26 revision in training data; verify against live spec)

The MCP authorization spec defines an OAuth2 profile where the MCP server acts as both a **Resource Server** (protects tools) and an **Authorization Proxy** (exposes metadata endpoints that point clients to the real authorization server). The MCP client never talks to the authorization server directly at first -- it discovers everything through the MCP server.

### Flow Sequence

```
MCP Client                    MCP Server                   LogTo (Auth Server)
    |                              |                              |
    |  1. GET /.well-known/        |                              |
    |     oauth-protected-resource |                              |
    |<----- resource metadata -----|                              |
    |  (includes auth server URL)  |                              |
    |                              |                              |
    |  2. GET /.well-known/        |                              |
    |     oauth-authorization-     |                              |
    |     server (at auth server)  |                              |
    |<----------------------------------------------metadata -----|
    |  (includes registration_endpoint,                           |
    |   authorization_endpoint, token_endpoint)                   |
    |                              |                              |
    |  3. POST /register           |                              |
    |     (Dynamic Client Reg)     |                              |
    |--------------------------------------------> register ----->|
    |<-----------------------------------------client_id/secret---|
    |                              |                              |
    |  4. Redirect user to         |                              |
    |     /authorize               |                              |
    |--------------------------------------------> authorize ---->|
    |     (PKCE code_challenge)    |                              |
    |<------------------------------------------auth_code --------|
    |                              |                              |
    |  5. POST /token              |                              |
    |     (code + code_verifier)   |                              |
    |--------------------------------------------> exchange ----->|
    |<-----------------------------------------access_token ------|
    |                              |                              |
    |  6. tools/call with          |                              |
    |     Authorization: Bearer    |                              |
    |------ tool request --------->|                              |
    |                     validate token                          |
    |                     (JWKS from auth server                  |
    |                      or introspection)                      |
    |<----- tool result -----------|                              |
```

### Step Details

1. **Protected Resource Metadata Discovery (RFC 9728):** Client hits `GET {mcp_server}/.well-known/oauth-protected-resource`. The MCP server responds with JSON including `authorization_servers: ["https://logto.local/oidc"]` and `resource: "https://mcp-server-url"`. This tells the client where to authenticate.

2. **Authorization Server Metadata Discovery (RFC 8414):** Client fetches `GET {auth_server}/.well-known/oauth-authorization-server`. LogTo responds with its metadata: `authorization_endpoint`, `token_endpoint`, `registration_endpoint`, `jwks_uri`, supported grant types, scopes, etc.

3. **Dynamic Client Registration (RFC 7591):** Client POSTs to `registration_endpoint` with desired `client_name`, `redirect_uris`, `grant_types`, `token_endpoint_auth_method`. LogTo returns `client_id` and optionally `client_secret`. Client caches these for future sessions.

4. **Authorization Code + PKCE (RFC 7636):** Client generates `code_verifier` and `code_challenge`, redirects user's browser to `authorization_endpoint` with `response_type=code`, `client_id`, `redirect_uri`, `code_challenge`, `code_challenge_method=S256`, and requested `scope`. User authenticates in LogTo. LogTo redirects back with `code`.

5. **Token Exchange:** Client POSTs `code`, `code_verifier`, `client_id`, `redirect_uri` to `token_endpoint`. LogTo returns `access_token` (JWT), `token_type: "Bearer"`, `expires_in`, optionally `refresh_token`.

6. **Tool Invocation with Bearer Token:** Client includes `Authorization: Bearer {access_token}` header on all subsequent MCP requests (JSON-RPC over HTTP/SSE). The MCP server validates the token before executing protected tools.

### Key MCP-Specific Details

- **Transport:** The MCP spec (2025-03-26) supports Streamable HTTP transport. OAuth2 applies to HTTP-based transports (not stdio).
- **401 Challenge:** When a client calls a protected tool without a valid token, the server MUST return HTTP 401 with a `WWW-Authenticate: Bearer` header, which triggers the client's OAuth2 discovery flow.
- **Scope mapping:** The MCP spec does not mandate a specific scope-to-tool mapping. This is a library design decision (see below).

---

## Recommended Architecture

### High-Level Component Diagram

```
+------------------------------------------------------------------+
|                        .NET Solution                              |
|                                                                   |
|  +-----------------------------+  +----------------------------+  |
|  |   McpOAuth2 Library         |  |   DiceMcpServer (Demo)     |  |
|  |   (NuGet package)           |  |   (ASP.NET Core app)       |  |
|  |                             |  |                            |  |
|  |  +----------------------+   |  |  +---------------------+   |  |
|  |  | OAuth2 Middleware     |   |  |  | Dice Tools          |   |  |
|  |  | - Token validation    |   |  |  | - Roll1d6 (public)  |   |  |
|  |  | - 401 challenges      |   |  |  | - RollXdY (auth)    |   |  |
|  |  +----------------------+   |  |  +---------------------+   |  |
|  |                             |  |                            |  |
|  |  +----------------------+   |  |  +---------------------+   |  |
|  |  | Metadata Endpoints    |   |  |  | Program.cs          |   |  |
|  |  | - Protected Resource  |   |  |  | - builder.AddMcp()  |   |  |
|  |  | - Proxy to auth srv   |   |  |  |   .WithOAuth2()     |   |  |
|  |  +----------------------+   |  |  +---------------------+   |  |
|  |                             |  |                            |  |
|  |  +----------------------+   |  |  +---------------------+   |  |
|  |  | [Authorize] Attribute |   |  |  | appsettings.json    |   |  |
|  |  | - Tool-level auth     |   |  |  | - LogTo URL, scopes |   |  |
|  |  +----------------------+   |  |  +---------------------+   |  |
|  |                             |  |                            |  |
|  |  +----------------------+   |  +----------------------------+  |
|  |  | Token Validation Svc  |   |                                 |
|  |  | - JWKS caching        |   |                                 |
|  |  | - Claims extraction   |   |                                 |
|  |  +----------------------+   |                                 |
|  |                             |                                 |
|  |  +----------------------+   |                                 |
|  |  | DI Extensions         |   |                                 |
|  |  | - AddMcpOAuth2()      |   |                                 |
|  |  +----------------------+   |                                 |
|  +-----------------------------+                                 |
+------------------------------------------------------------------+
```

### Component Boundaries

| Component | Responsibility | Communicates With |
|-----------|---------------|-------------------|
| **McpOAuth2 Library** | All OAuth2 complexity: metadata endpoints, token validation, authorization attribute, DI registration | ASP.NET Core pipeline, Auth Server (LogTo) via JWKS |
| **Protected Resource Metadata Endpoint** | Serves `/.well-known/oauth-protected-resource` JSON with auth server URL and resource identifier | MCP clients (discovery) |
| **Token Validation Service** | Validates JWT access tokens using JWKS from auth server, caches signing keys, extracts claims | Auth server JWKS endpoint, ASP.NET auth pipeline |
| **OAuth2 Middleware** | Intercepts MCP HTTP requests, extracts Bearer token, triggers validation, returns 401 on failure | ASP.NET Core middleware pipeline |
| **McpAuthorize Attribute** | Marks individual MCP tools as requiring authentication, optionally specifying required scopes | MCP tool dispatch pipeline |
| **DI Extensions** | `AddMcpOAuth2(options)` configures all services in one call | ASP.NET Core DI container |
| **DiceMcpServer (Demo)** | Hosts two MCP tools, references library, provides config | McpOAuth2 library, MCP SDK |

---

## Library Boundary: What Goes Where

This is the most critical architectural decision. The boundary must be clean enough that a new MCP server developer only needs: (1) reference the NuGet package, (2) call `AddMcpOAuth2()`, (3) put `[McpAuthorize]` on protected tools.

### In the Library (McpOAuth2)

| Concern | Implementation |
|---------|---------------|
| Protected Resource Metadata endpoint | Auto-registered endpoint at `/.well-known/oauth-protected-resource` |
| JWT Bearer token validation | ASP.NET Core Authentication scheme using `Microsoft.AspNetCore.Authentication.JwtBearer` under the hood |
| JWKS key caching | Fetches and caches signing keys from auth server's `jwks_uri` |
| 401 WWW-Authenticate responses | Middleware that returns proper challenge when token missing/invalid |
| `[McpAuthorize]` attribute | Custom attribute for MCP tool methods to declare auth requirement |
| `[McpAuthorize(Scope = "dice:roll")]` | Optional scope requirement on individual tools |
| Tool dispatch interceptor | Hook into MCP SDK's tool invocation pipeline to check auth before execution |
| Configuration model | `McpOAuth2Options` class: `AuthorizationServerUrl`, `ResourceIdentifier`, `RequiredScopes`, `Audience` |
| DI registration | `IServiceCollection.AddMcpOAuth2(Action<McpOAuth2Options>)` extension method |
| `IMcpAuthContext` | Interface to access current user's claims/scopes from within a tool method |

### In the MCP Server (Consumer)

| Concern | Implementation |
|---------|---------------|
| Tool business logic | The actual tool methods (roll dice, query data, etc.) |
| Configuration values | `appsettings.json` with LogTo URL, audience, scopes |
| MCP SDK setup | `builder.Services.AddMcpServer()` (from official SDK) |
| OAuth2 registration | `builder.Services.AddMcpOAuth2(options => { ... })` |
| Tool registration | Standard MCP SDK tool registration with `[McpAuthorize]` on protected ones |
| Transport setup | `app.MapMcp()` for Streamable HTTP (from official SDK) |

### NOT in the Library

| Concern | Reason |
|---------|--------|
| Dynamic Client Registration endpoint | This is the auth server's responsibility (LogTo handles it) |
| Authorization endpoint / login UI | Auth server's responsibility |
| Token issuance | Auth server's responsibility |
| Client-side OAuth2 flow | That's the MCP client's responsibility |
| MCP protocol implementation | That's the official MCP C# SDK's responsibility |

---

## Tool-Level Authorization

**Recommendation: Custom attribute + MCP tool dispatch interceptor**

**Confidence: MEDIUM** (pattern is well-established in .NET; exact integration point with MCP C# SDK needs verification)

### Approach: `[McpAuthorize]` Attribute

```csharp
// Public tool -- no attribute, no auth required
[McpServerTool, Description("Roll 1d6")]
public static int Roll1d6()
{
    return Random.Shared.Next(1, 7);
}

// Protected tool -- requires valid token
[McpServerTool, Description("Roll XdY dice")]
[McpAuthorize]
public static int[] RollXdY(
    [Description("Number of dice")] int x,
    [Description("Number of sides")] int y,
    IMcpAuthContext authContext)  // Injected by DI
{
    // authContext.User has claims, authContext.Scopes has granted scopes
    return Enumerable.Range(0, x)
        .Select(_ => Random.Shared.Next(1, y + 1))
        .ToArray();
}

// Protected tool with specific scope requirement
[McpServerTool, Description("Roll with advantage")]
[McpAuthorize(Scope = "dice:advantage")]
public static int RollWithAdvantage(int sides) { ... }
```

### Why Attributes Over Alternatives

| Approach | Verdict | Reason |
|----------|---------|--------|
| **Custom `[McpAuthorize]` attribute** | CHOSEN | Declarative, zero boilerplate, familiar to .NET developers, inspectable at dispatch time |
| ASP.NET `[Authorize]` policy | Rejected | ASP.NET policies work at the HTTP endpoint level, not at the MCP tool level. MCP tools share a single HTTP endpoint. |
| Manual `if (!authenticated)` checks | Rejected | Boilerplate, error-prone, violates DRY |
| Middleware-only (all-or-nothing) | Rejected | Can't have mixed public/protected tools on same server |

### Implementation Strategy

The library registers an **MCP tool dispatch interceptor** (or wraps the tool invocation pipeline). Before a tool executes:

1. Check if the tool method has `[McpAuthorize]`.
2. If yes, check that the HTTP request has a valid Bearer token (already validated by JWT middleware).
3. If `Scope` is specified, check that the token's `scope` claim includes the required value.
4. If auth fails, return MCP error response with appropriate error code. The HTTP layer returns 401.
5. If auth passes, populate `IMcpAuthContext` and proceed with tool execution.

---

## Token Validation at the Tool Level

**Confidence: HIGH** (standard JWT validation in ASP.NET Core, well-documented)

### Flow

```
HTTP Request with Authorization: Bearer <JWT>
    |
    v
ASP.NET Core Authentication Middleware
    |-- Extracts JWT from Authorization header
    |-- Validates signature using cached JWKS from LogTo
    |-- Validates issuer (LogTo URL)
    |-- Validates audience (MCP server resource identifier)
    |-- Validates expiration
    |-- Sets HttpContext.User with claims
    |
    v
MCP Streamable HTTP Endpoint (single endpoint for all tools)
    |
    v
MCP Tool Dispatch (from MCP SDK)
    |
    v
McpOAuth2 Interceptor (from library)
    |-- Reads [McpAuthorize] from tool method
    |-- If no attribute: proceed (public tool)
    |-- If attribute present:
    |     |-- HttpContext.User.Identity.IsAuthenticated?
    |     |-- Required scope present in claims?
    |     |-- YES: populate IMcpAuthContext, proceed
    |     |-- NO: return 401 / MCP error
    |
    v
Tool Method Executes
```

### Key Validation Parameters

| Parameter | Value Source | Purpose |
|-----------|-------------|---------|
| `Authority` / `Issuer` | `McpOAuth2Options.AuthorizationServerUrl` | Must match `iss` claim in JWT |
| `Audience` | `McpOAuth2Options.Audience` (or `ResourceIdentifier`) | Must match `aud` claim in JWT |
| `JWKS URI` | Auto-discovered from auth server metadata | Public keys for signature validation |
| `ValidateLifetime` | Always `true` | Reject expired tokens |
| `ClockSkew` | 5 minutes (default) | Tolerance for clock drift |

### Token Validation is NOT Per-Tool

Important: JWT validation happens once per HTTP request in the ASP.NET middleware pipeline. The McpOAuth2 interceptor at the tool level does NOT re-validate the token. It only checks:
- Was authentication successful? (`HttpContext.User.Identity.IsAuthenticated`)
- Does this tool require auth? (`[McpAuthorize]`)
- Are required scopes present? (claim check)

This is efficient -- token crypto happens once, tool dispatch does cheap claim checks.

---

## Key Interfaces and Classes

### Public API Surface

```csharp
namespace McpOAuth2;

// --- Configuration ---

public class McpOAuth2Options
{
    /// <summary>Base URL of the authorization server (e.g., "https://logto.local/oidc")</summary>
    public string AuthorizationServerUrl { get; set; }

    /// <summary>Resource identifier for this MCP server (used as audience)</summary>
    public string ResourceIdentifier { get; set; }

    /// <summary>Additional scopes the server recognizes</summary>
    public List<string> Scopes { get; set; } = new();

    /// <summary>Clock skew tolerance for token validation (default: 5 min)</summary>
    public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(5);
}

// --- DI Extension ---

public static class McpOAuth2Extensions
{
    /// <summary>Adds MCP OAuth2 services: metadata endpoint, JWT validation, tool interceptor</summary>
    public static IServiceCollection AddMcpOAuth2(
        this IServiceCollection services,
        Action<McpOAuth2Options> configure);

    /// <summary>Maps the .well-known metadata endpoints</summary>
    public static IEndpointRouteBuilder MapMcpOAuth2Metadata(
        this IEndpointRouteBuilder endpoints);
}

// --- Tool-Level Authorization ---

[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public class McpAuthorizeAttribute : Attribute
{
    /// <summary>Required scope (optional). If set, token must contain this scope.</summary>
    public string? Scope { get; set; }
}

// --- Auth Context (injectable into tools) ---

public interface IMcpAuthContext
{
    /// <summary>Whether the current request is authenticated</summary>
    bool IsAuthenticated { get; }

    /// <summary>The authenticated user's claims</summary>
    ClaimsPrincipal? User { get; }

    /// <summary>Scopes granted in the access token</summary>
    IReadOnlySet<string> Scopes { get; }

    /// <summary>The subject (user ID) from the token</summary>
    string? Subject { get; }
}

// --- Internal (not public, but important for architecture) ---

// ProtectedResourceMetadataEndpoint - serves /.well-known/oauth-protected-resource
// McpToolAuthorizationFilter - intercepts tool dispatch, checks [McpAuthorize]
// JwksKeyProvider - fetches and caches JWKS from auth server
```

---

## Project/Solution Structure

**Confidence: HIGH** (.NET solution structure is well-established)

```
McpOAuth2.sln
|
+-- src/
|   +-- McpOAuth2/                          # The reusable library
|   |   +-- McpOAuth2.csproj                # Class library, targets net8.0 or net9.0
|   |   +-- McpOAuth2Options.cs             # Configuration POCO
|   |   +-- McpOAuth2Extensions.cs          # AddMcpOAuth2() + MapMcpOAuth2Metadata()
|   |   +-- McpAuthorizeAttribute.cs        # [McpAuthorize] attribute
|   |   +-- IMcpAuthContext.cs              # Interface for accessing auth info in tools
|   |   +-- Internal/
|   |   |   +-- McpAuthContext.cs            # Implementation of IMcpAuthContext
|   |   |   +-- ProtectedResourceMetadata.cs # Metadata model + endpoint handler
|   |   |   +-- McpToolAuthFilter.cs         # Tool dispatch interceptor
|   |   |   +-- JwksCachingKeyProvider.cs    # JWKS fetching + caching
|   |
|   +-- DiceMcpServer/                      # Demo MCP server
|       +-- DiceMcpServer.csproj            # ASP.NET Core web app
|       +-- Program.cs                      # Minimal API setup
|       +-- Tools/
|       |   +-- DiceTools.cs                # Roll1d6 (public) + RollXdY (protected)
|       +-- appsettings.json               # LogTo config
|       +-- appsettings.Development.json    # Local LogTo URL
|
+-- tests/
|   +-- McpOAuth2.Tests/                    # Unit tests for library
|   |   +-- McpOAuth2.Tests.csproj
|   |   +-- TokenValidationTests.cs
|   |   +-- MetadataEndpointTests.cs
|   |   +-- AuthFilterTests.cs
|   |
|   +-- DiceMcpServer.Tests/               # Integration tests
|       +-- DiceMcpServer.Tests.csproj
|       +-- DiceToolsIntegrationTests.cs
|
+-- McpOAuth2.sln
```

### Project References

```
DiceMcpServer --> McpOAuth2 (project reference during dev, NuGet later)
DiceMcpServer --> ModelContextProtocol (official MCP C# SDK)
McpOAuth2 --> Microsoft.AspNetCore.Authentication.JwtBearer
McpOAuth2 --> ModelContextProtocol (for tool dispatch integration)
```

### Demo Server Program.cs (target developer experience)

```csharp
var builder = WebApplication.CreateBuilder(args);

// 1. Add MCP server (official SDK)
builder.Services.AddMcpServer()
    .WithTools<DiceTools>();

// 2. Add OAuth2 (our library -- one line)
builder.Services.AddMcpOAuth2(options =>
{
    options.AuthorizationServerUrl = "https://logto.local/oidc";
    options.ResourceIdentifier = "https://dice.mcp.local";
});

var app = builder.Build();

// 3. Map metadata endpoints (library)
app.MapMcpOAuth2Metadata();

// 4. Map MCP endpoint (official SDK)
app.MapMcp();

app.Run();
```

This is the target: **4 lines of configuration** to add full OAuth2 to any MCP server.

---

## Data Flow: OAuth2 Through the System

### Request Processing Pipeline

```
Incoming HTTP Request
    |
    +-- Is it /.well-known/oauth-protected-resource?
    |   YES --> ProtectedResourceMetadata endpoint (library)
    |           Returns: { resource, authorization_servers }
    |
    +-- Is it an MCP JSON-RPC request?
        |
        +-- ASP.NET Authentication Middleware
        |   Extracts Bearer token, validates JWT
        |   Sets HttpContext.User (or anonymous if no token)
        |
        +-- MCP SDK processes JSON-RPC
        |   Determines which tool to invoke
        |
        +-- McpToolAuthFilter (library interceptor)
        |   Checks [McpAuthorize] on target tool
        |   |
        |   +-- No attribute: ALLOW (public tool)
        |   +-- Attribute, valid auth: ALLOW, inject IMcpAuthContext
        |   +-- Attribute, no/invalid auth: DENY (401)
        |
        +-- Tool method executes
        |   Can access IMcpAuthContext if needed
        |
        +-- Response returned to client
```

### Token Lifecycle (Server-Side View)

```
1. First request without token
   --> Tool has [McpAuthorize]
   --> 401 + WWW-Authenticate: Bearer
   --> Client begins OAuth2 discovery flow

2. Client obtains token from LogTo
   (discovery, DCR, authorize, token -- all client-side)

3. Subsequent requests with Bearer token
   --> JWT middleware validates (signature, issuer, audience, expiry)
   --> Tool executes with authenticated context

4. Token expires
   --> JWT middleware rejects
   --> 401 returned
   --> Client refreshes token (or re-authenticates)
```

---

## Suggested Build Order

Build order follows dependency chain. Each phase builds on the previous.

### Phase 1: Foundation (Library Skeleton + Metadata)

**Build first because everything else depends on this.**

- McpOAuth2 project setup (class library)
- `McpOAuth2Options` configuration model
- `AddMcpOAuth2()` DI extension (registers services)
- Protected Resource Metadata endpoint (`/.well-known/oauth-protected-resource`)
- Basic DiceMcpServer with public Roll1d6 tool (no auth yet)

**Validates:** MCP server works, metadata endpoint is discoverable.

### Phase 2: Token Validation

**Build second because auth checks depend on validated tokens.**

- JWT Bearer authentication integration
- JWKS caching from LogTo
- `IMcpAuthContext` interface + implementation
- Token validation configuration (issuer, audience)

**Validates:** Server can validate tokens issued by LogTo.

### Phase 3: Tool-Level Authorization

**Build third because it requires both metadata (Phase 1) and token validation (Phase 2).**

- `[McpAuthorize]` attribute
- `McpToolAuthFilter` interceptor in tool dispatch pipeline
- Scope-based authorization
- 401 challenge responses for unauthenticated requests

**Validates:** Protected tools reject unauthenticated requests, public tools remain open.

### Phase 4: Demo Server Completion

**Build last -- it exercises the full library.**

- Protected RollXdY tool with `[McpAuthorize]`
- End-to-end testing with an MCP client
- LogTo configuration (API resource, scopes, DCR settings)

**Validates:** Complete OAuth2 flow works end-to-end with a real client.

### Dependency Graph

```
Phase 1: Foundation
    |
    v
Phase 2: Token Validation
    |
    v
Phase 3: Tool Authorization
    |
    v
Phase 4: Demo + E2E
```

---

## Patterns to Follow

### Pattern 1: ASP.NET Core Service Extension Pattern

**What:** Expose library functionality through `IServiceCollection` and `IEndpointRouteBuilder` extension methods.

**When:** Always. This is the standard .NET way to package middleware/services.

**Why:** Familiar to all .NET developers. One line to add, one line to map. Discoverable via IntelliSense.

```csharp
// Registration
builder.Services.AddMcpOAuth2(options => { ... });

// Endpoint mapping
app.MapMcpOAuth2Metadata();
```

### Pattern 2: Options Pattern with Validation

**What:** Use `IOptions<McpOAuth2Options>` with validation to fail fast on misconfiguration.

**When:** Always for configuration.

```csharp
services.AddOptions<McpOAuth2Options>()
    .Configure(configure)
    .ValidateDataAnnotations()  // [Required] etc.
    .ValidateOnStart();         // Fail at startup, not at first request
```

### Pattern 3: Attribute-Based Authorization

**What:** Use custom attributes on tool methods to declare auth requirements declaratively.

**When:** For per-tool authorization decisions.

**Why:** Keeps authorization declaration close to the tool definition. No separate configuration files to maintain.

### Pattern 4: Scoped Auth Context

**What:** Register `IMcpAuthContext` as scoped service, populated per-request from `HttpContext.User`.

**When:** Tools need to access the authenticated user's identity.

**Why:** Clean dependency injection, testable (mock `IMcpAuthContext` in tests), no direct `HttpContext` coupling in tool code.

---

## Anti-Patterns to Avoid

### Anti-Pattern 1: Coupling Library to Specific Auth Server

**What:** Hardcoding LogTo-specific behavior in the library.

**Why bad:** Library becomes unusable with any other OAuth2 provider (Keycloak, Auth0, Entra ID).

**Instead:** Library works with standard OAuth2/OIDC. LogTo-specific config goes in `appsettings.json` of the consuming server. The library only needs `AuthorizationServerUrl` -- everything else is discovered via standard metadata endpoints.

### Anti-Pattern 2: Per-Tool HTTP Endpoints

**What:** Creating separate HTTP endpoints for each MCP tool to use ASP.NET `[Authorize]`.

**Why bad:** MCP uses a single endpoint for all JSON-RPC calls. Tools are dispatched within the MCP protocol, not at the HTTP routing level.

**Instead:** Implement authorization at the MCP tool dispatch level using the custom `[McpAuthorize]` attribute and interceptor.

### Anti-Pattern 3: Manual Token Parsing in Tools

**What:** Tools directly reading `Authorization` header and parsing JWTs.

**Why bad:** Duplicated logic, security risk (easy to get validation wrong), tight coupling.

**Instead:** Middleware handles all token validation. Tools receive `IMcpAuthContext` with validated claims.

### Anti-Pattern 4: Blocking JWKS Fetches

**What:** Fetching JWKS synchronously on every request.

**Why bad:** Performance disaster, auth server dependency on every request.

**Instead:** Use `Microsoft.IdentityModel.Protocols.OpenIdConnect` which handles JWKS caching and periodic refresh automatically. The `JwtBearerHandler` does this by default.

---

## Scalability Considerations

| Concern | Demo (1 user) | Production (100+ users) | Notes |
|---------|---------------|-------------------------|-------|
| Token validation | In-memory JWKS cache | Same (JWKS cache is automatic) | No change needed |
| Key rotation | Handled by JWKS refresh | Same | Default refresh interval is 24h with automatic retry |
| Session state | Stateless (JWT) | Stateless (JWT) | Library stores no state -- all in the token |
| Multiple MCP servers | N/A | Each server references library, configures own audience | Library is stateless, no coordination needed |
| Rate limiting | Not needed | Add ASP.NET rate limiting middleware | Outside library scope |

---

## Integration with Official MCP C# SDK

**Confidence: LOW** (SDK integration point is the least certain part; the official C# SDK's tool dispatch pipeline may or may not expose the extension points assumed here. Verify during Phase 1.)

The official MCP C# SDK (`ModelContextProtocol` NuGet package) provides:
- `AddMcpServer()` for DI registration
- `[McpServerTool]` attribute for tool methods
- `MapMcp()` for Streamable HTTP transport endpoint
- Tool dispatch pipeline

**Critical verification needed:** The library needs to intercept tool dispatch to check `[McpAuthorize]`. The exact mechanism depends on what the SDK exposes:

| SDK Provides | Library Strategy |
|-------------|-----------------|
| Tool invocation filter/interceptor API | Register `McpToolAuthFilter` as an interceptor |
| Middleware pipeline before tool dispatch | Add auth check middleware |
| Neither (closed pipeline) | Wrap the tool methods at registration time using a decorator/proxy pattern |

**Fallback strategy:** If the SDK does not expose an interception point, the library can wrap tool registration: instead of registering tools directly, register proxy methods that check auth before delegating to the real tool. This is less elegant but always works.

---

## Sources and Confidence

| Source | Type | Confidence Note |
|--------|------|----------------|
| MCP Specification (2025-03-26 revision) | Training data | MEDIUM -- spec may have evolved since training cutoff |
| RFC 7591 (Dynamic Client Registration) | Standard | HIGH -- stable RFC |
| RFC 7636 (PKCE) | Standard | HIGH -- stable RFC |
| RFC 8414 (Authorization Server Metadata) | Standard | HIGH -- stable RFC |
| RFC 9728 (Protected Resource Metadata) | Standard | MEDIUM -- newer RFC, verify MCP spec references it |
| ASP.NET Core JWT Bearer auth | Training data | HIGH -- stable, well-documented |
| Official MCP C# SDK | Training data | LOW -- SDK is actively evolving, verify API surface |
| LogTo OAuth2/OIDC support | Training data | MEDIUM -- verify DCR support in current LogTo version |
