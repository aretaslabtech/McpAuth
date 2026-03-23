# McpAuth Usage Guide

McpAuth is a reusable C# library that adds MCP OAuth2 authentication to ASP.NET Core MCP servers. It handles OIDC discovery, JWT Bearer validation, per-tool authorization via `[McpAuthorize]`, Dynamic Client Registration (RFC 7591), and Protected Resource Metadata (RFC 9728). This guide covers integration, advanced configuration options, architecture internals, end-to-end verification, GitHub Packages feed setup, and troubleshooting common issues.

## Integration

This section walks through integrating McpAuth into an ASP.NET Core MCP server, step by step. The DiceServer demo project serves as the concrete example.

### 1. Add the NuGet Package

```bash
dotnet add package Aretaslab.McpAuth --source github
```

If you haven't configured the GitHub Packages feed yet, see [Installing from GitHub Packages](#installing-from-github-packages) below.

### 2. Configure MCP OAuth2 Services

Call `AddMcpOAuth2()` on the service collection, providing at minimum the `AuthServerUrl`. The four most commonly configured properties are `AuthServerUrl`, `Audience`, `ServerUrl`, and `ScopesSupported`:

```csharp
using McpAuth.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMcpOAuth2(options =>
{
    options.AuthServerUrl = "https://auth.example.com/realms/my-realm";
    options.Audience = "my-server";           // Optional: DCR fills this if null
    options.ServerUrl = "https://mcp.example.com";
    options.ScopesSupported = ["my:scope"];
});
```

`AddMcpOAuth2()` registers:
- JWT Bearer authentication with OIDC auto-discovery
- MCP challenge scheme (for `WWW-Authenticate: Bearer` with `resource_metadata` URI)
- Authorization services
- `IMcpAuthContext` as a scoped service (available in your tool methods via DI)
- DCR services (only when `Audience` is null)

### 3. Register the MCP Server with Authorization Filters

Chain `AddAuthorizationFilters()` and wire `McpAuthorizationFilter.Create()` into the request filter pipeline:

```csharp
using McpAuth.Authorization;

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<DiceTools>()
    .AddAuthorizationFilters()
    .WithRequestFilters(filters =>
    {
        filters.AddCallToolFilter(McpAuthorizationFilter.Create());
    });
```

`AddAuthorizationFilters()` registers the authorization filter infrastructure. `McpAuthorizationFilter.Create()` returns the filter delegate that enforces `[McpAuthorize]` at the MCP SDK level.

### 4. Wire Middleware and Map Endpoints

Call `MapMcpOAuth2Metadata()` before `MapMcp()` to ensure the authentication and authorization middleware runs before MCP endpoint handling:

```csharp
var app = builder.Build();

app.MapMcpOAuth2Metadata();
app.MapMcp();

app.Run("http://localhost:3000");
```

`MapMcpOAuth2Metadata()` wires `UseAuthentication()` and `UseAuthorization()` into the pipeline. The MCP auth handler automatically serves the `/.well-known/oauth-protected-resource` endpoint -- no explicit route mapping needed.

### 5. Decorate Tools with `[McpAuthorize]`

Mark individual tool methods as requiring authentication and specific scopes:

```csharp
using McpAuth.Authorization;
using ModelContextProtocol.Server;

[McpServerToolType]
public sealed class DiceTools
{
    // Public tool -- no auth required
    [McpServerTool, Description("Roll a single six-sided die.")]
    public static int RollD6()
    {
        return Random.Shared.Next(1, 7);
    }

    // Protected tool -- requires dice:roll scope
    [McpServerTool, Description("Roll x dice with y faces each.")]
    [McpAuthorize(Scopes = ["dice:roll"])]
    public static string RollXdY(int x, int y)
    {
        var rolls = Enumerable.Range(0, x)
            .Select(_ => Random.Shared.Next(1, y + 1))
            .ToArray();
        return JsonSerializer.Serialize(new { rolls, total = rolls.Sum() });
    }
}
```

Public tools (without `[McpAuthorize]`) work for any caller regardless of authentication state. Protected tools reject unauthenticated calls and calls with insufficient scopes.

### Complete DiceServer Example

For reference, here is the complete `Program.cs` from the DiceServer demo:

```csharp
using McpAuth.Authorization;
using McpAuth.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMcpOAuth2(options =>
{
    options.AuthServerUrl = builder.Configuration.GetValue<string>("McpAuth:AuthServerUrl")
        ?? "https://auth.aretaslab.tech/realms/mcp-dice";
    options.Audience = builder.Configuration.GetValue<string>("McpAuth:Audience")
        ?? "dice-server";
    options.ServerUrl = builder.Configuration.GetValue<string>("McpAuth:ServerUrl")
        ?? "https://mcp-dice.aretaslab.tech";
    options.ScopesSupported = ["dice:roll"];
});

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<DiceTools>()
    .AddAuthorizationFilters()
    .WithRequestFilters(filters =>
    {
        filters.AddCallToolFilter(McpAuthorizationFilter.Create());
    });

var app = builder.Build();

app.MapMcpOAuth2Metadata();
app.MapMcp();

app.Run("http://localhost:3000");
```

## McpAuthOptions Reference

All configuration is done through `McpAuthOptions`, passed to `AddMcpOAuth2()`.

| Property | Type | Default | Description |
|----------|------|---------|-------------|
| AuthServerUrl | string | (required) | Base URL of the Keycloak realm (e.g., `https://auth.example.com/realms/my-realm`). Used as JWT Authority for OIDC discovery and as `authorization_servers` in Protected Resource Metadata. |
| Audience | string? | null | Expected `aud` claim in JWT tokens. When null, `DcrHostedService` registers a client at startup and sets this automatically to the returned `client_id`. |
| ServerUrl | string? | null | URL of this MCP server. Used in the `resource` field of Protected Resource Metadata (RFC 9728). |
| ClockSkew | TimeSpan | 1 minute | Tolerance for token expiration. Overrides .NET's default of 5 minutes. Tokens expired within this window are accepted with a warning log. |
| JwksCacheInterval | TimeSpan? | null (24h) | Interval for automatic JWKS key refresh. Delegates to `JwtBearerOptions.AutomaticRefreshInterval`. When null, uses the JWT Bearer handler default of 24 hours. |
| ScopesSupported | List\<string\> | ["mcp:tools"] | OAuth scopes advertised in Protected Resource Metadata and available for `[McpAuthorize]` enforcement. |
| RequireHttpsMetadata | bool | false | Whether to require HTTPS for OIDC metadata endpoints. Set to `true` in production environments. |

### Advanced Configuration Example

```csharp
builder.Services.AddMcpOAuth2(options =>
{
    options.AuthServerUrl = "https://auth.example.com/realms/my-realm";
    options.ServerUrl = "https://mcp.example.com";
    options.ScopesSupported = ["my:scope"];
    options.ClockSkew = TimeSpan.FromSeconds(30);
    options.JwksCacheInterval = TimeSpan.FromHours(1);
    options.RequireHttpsMetadata = true;
});
```

## Architecture

### Dynamic Client Registration (DcrHostedService)

When `Audience` is null at startup, `DcrHostedService` runs as an `IHostedService` before Kestrel starts accepting connections. It follows this lifecycle:

1. **Check for configured audience** -- if `McpAuthOptions.Audience` is already set, DCR is skipped entirely.
2. **Check for persisted registration** -- looks for `dcr-registration.json` on disk. If found, loads the persisted `client_id` and sets `McpAuthOptions.Audience` to it.
3. **Perform DCR** -- discovers the `registration_endpoint` from the OIDC discovery document (`/.well-known/openid-configuration`), then POSTs a registration request with `grant_types: ["client_credentials"]` and `token_endpoint_auth_method: client_secret_basic`.
4. **Persist and configure** -- saves the DCR response (including `client_id` and `client_secret`) to `dcr-registration.json` so restarts reuse the same client. Sets `McpAuthOptions.Audience` to the returned `client_id`.

If DCR fails (Keycloak unreachable, Trusted Hosts policy blocking registration, invalid realm), the `DcrHostedService` throws and blocks server startup. This is intentional: a server without a valid `Audience` would reject ALL tokens since the custom `AudienceValidator` returns `false` when `Audience` is null.

The persisted file `dcr-registration.json` is stored in `AppContext.BaseDirectory` (typically the build output directory). Delete this file to force a fresh DCR registration on next startup.

### Authorization Filter (McpAuthorizationFilter)

`McpAuthorizationFilter.Create()` returns an `McpRequestFilter` delegate that runs in the MCP SDK's tool filter pipeline -- not in HTTP middleware. This means authorization decisions happen at the MCP protocol level, not at the HTTP level.

For each `tools/call` request, the filter:

1. **Checks for `[McpAuthorize]` attribute** via `context.MatchedPrimitive.Metadata` -- this is the MCP SDK mechanism for accessing tool method metadata.
2. **Hydrates `IMcpAuthContext`** from `context.User` for ALL calls (public and protected). The auth context is stored in `context.Items["McpAuthContext"]` and is also available via DI as `IMcpAuthContext` (resolved from `HttpContext.Items` by the scoped factory).
3. **If `[McpAuthorize]` is present**, enforces two checks:
   - **Authentication**: rejects unauthenticated calls with `"Authentication required. Provide a valid Bearer token."` and `isError: true`.
   - **Scope checking**: rejects calls with missing scopes with `"Insufficient scope. Missing: {scopes}"` and `isError: true`. All listed scopes in the attribute must be present in the token.
4. **Public tools** (without `[McpAuthorize]`) pass through to execution regardless of whether the caller is authenticated or not.

### JWT Bearer Pipeline

`AddMcpOAuth2()` configures ASP.NET Core's JWT Bearer handler with OIDC auto-discovery from `AuthServerUrl`. The handler validates:

- **Issuer** -- must match the `AuthServerUrl` exactly.
- **Audience** -- uses a custom `AudienceValidator` that reads the audience from the singleton `McpAuthOptions` instance. This allows DCR to update the audience after startup without reconfiguring the handler.
- **Lifetime** -- validates `exp` claim with the configured `ClockSkew` tolerance. Tokens accepted within the clock skew margin produce a warning log.
- **Signing key** -- validated against JWKS keys fetched from the OIDC discovery endpoint. Keys are cached per `JwksCacheInterval`.

The MCP challenge scheme (`AddMcp()`) ensures that HTTP 401 responses include a `WWW-Authenticate: Bearer` header with the `resource_metadata` URI pointing to `/.well-known/oauth-protected-resource`, as specified by RFC 9728. This allows MCP clients to discover the authorization server automatically.

## Verification

Use these curl commands to verify your MCP server is correctly configured. All examples assume the server is running on `http://localhost:3000`.

### Check Protected Resource Metadata

```bash
curl http://localhost:3000/.well-known/oauth-protected-resource | jq .
```

Expected output:

```json
{
  "resource": "https://mcp.example.com",
  "authorization_servers": ["https://auth.example.com/realms/my-realm"],
  "scopes_supported": ["dice:roll"]
}
```

The response includes the `resource` URL (from `ServerUrl`), the Keycloak realm URL (from `AuthServerUrl`), and the advertised scopes (from `ScopesSupported`).

### Initialize an MCP Session

All MCP tool calls require an active session. Send an `initialize` request:

```bash
curl -s -D /dev/stderr -X POST http://localhost:3000/ \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -d '{
    "jsonrpc": "2.0",
    "id": 1,
    "method": "initialize",
    "params": {
      "protocolVersion": "2025-03-26",
      "capabilities": {},
      "clientInfo": {"name": "test", "version": "1.0"}
    }
  }'
```

Note the `Mcp-Session-Id` header in the response -- you'll need it for subsequent requests.

### Call a Public Tool (No Token)

```bash
curl -s -X POST http://localhost:3000/ \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -H "Mcp-Session-Id: <SESSION_ID>" \
  -d '{
    "jsonrpc": "2.0",
    "id": 2,
    "method": "tools/call",
    "params": {"name": "roll_d6", "arguments": {}}
  }'
```

Expected: a JSON-RPC result with a dice roll value (1-6). No `Authorization` header needed.

### Call a Protected Tool Without Token (Expect Error)

```bash
curl -s -X POST http://localhost:3000/ \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -H "Mcp-Session-Id: <SESSION_ID>" \
  -d '{
    "jsonrpc": "2.0",
    "id": 3,
    "method": "tools/call",
    "params": {"name": "roll_xd_y", "arguments": {"x": 2, "y": 6}}
  }'
```

Expected: `"isError": true` with message `"Authentication required. Provide a valid Bearer token."`

### Call a Protected Tool With Valid Token (Full Flow)

This is the complete OAuth2 flow: register a client via DCR, obtain a token, initialize an authenticated session, and call the protected tool.

**Step 1: Discover the registration endpoint**

```bash
REG_ENDPOINT=$(curl -sf "$KC_URL/realms/$KC_REALM/.well-known/openid-configuration" \
  | jq -r '.registration_endpoint')
```

**Step 2: Register a client via DCR (RFC 7591)**

```bash
DCR_RESPONSE=$(curl -sf -X POST "$REG_ENDPOINT" \
  -H "Content-Type: application/json" \
  -d '{
    "client_name": "my-test-client",
    "grant_types": ["client_credentials"],
    "token_endpoint_auth_method": "client_secret_basic"
  }')
CLIENT_ID=$(echo "$DCR_RESPONSE" | jq -r '.client_id')
CLIENT_SECRET=$(echo "$DCR_RESPONSE" | jq -r '.client_secret')
```

**Step 3: Obtain an access token with the required scope**

```bash
TOKEN=$(curl -sf -X POST "$KC_URL/realms/$KC_REALM/protocol/openid-connect/token" \
  -d "client_id=$CLIENT_ID&client_secret=$CLIENT_SECRET&grant_type=client_credentials&scope=dice:roll" \
  | jq -r '.access_token')
```

**Step 4: Initialize an authenticated MCP session**

```bash
AUTH_HEADERS=$(mktemp)
curl -sf -D "$AUTH_HEADERS" -X POST http://localhost:3000/ \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{
    "jsonrpc": "2.0",
    "id": 1,
    "method": "initialize",
    "params": {
      "protocolVersion": "2025-03-26",
      "capabilities": {},
      "clientInfo": {"name": "auth-test", "version": "1.0"}
    }
  }'
AUTH_SESSION=$(grep -i "mcp-session-id" "$AUTH_HEADERS" | awk '{print $2}' | tr -d '\r')
```

> **Important:** You must create a new session for authenticated calls. The MCP SDK enforces user consistency within a session, so you cannot reuse an anonymous session for authenticated requests.

**Step 5: Call the protected tool**

```bash
curl -s -X POST http://localhost:3000/ \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -H "Authorization: Bearer $TOKEN" \
  -H "Mcp-Session-Id: $AUTH_SESSION" \
  -d '{
    "jsonrpc": "2.0",
    "id": 2,
    "method": "tools/call",
    "params": {"name": "roll_xd_y", "arguments": {"x": 3, "y": 6}}
  }'
```

Expected: a JSON-RPC result with `rolls` array and `total`.

For the complete automated E2E validation, see `scripts/e2e-validate.sh`.

## Installing from GitHub Packages

The McpAuth library is published as `Aretaslab.McpAuth` on GitHub Packages. Follow these steps to configure the NuGet feed and install the package.

### 1. Create a GitHub Personal Access Token

Go to [https://github.com/settings/tokens](https://github.com/settings/tokens) and create a **classic** personal access token with the `read:packages` scope. Fine-grained tokens do not work with GitHub Packages NuGet feeds.

### 2. Add the GitHub Packages NuGet Source

```bash
dotnet nuget add source "https://nuget.pkg.github.com/OWNER/index.json" \
  --name github --username OWNER --password YOUR_PAT \
  --store-password-in-clear-text
```

Replace `OWNER` with the GitHub organization or user that owns the repository. The `--store-password-in-clear-text` flag is required on Linux and macOS.

### 3. Install the Package

```bash
dotnet add package Aretaslab.McpAuth --source github
```

### NuGet.Config Alternative

For CI/CD or team setups, add the source to a `NuGet.Config` file at the solution root:

```xml
<?xml version="1.0" encoding="utf-8"?>
<configuration>
  <packageSources>
    <add key="github" value="https://nuget.pkg.github.com/OWNER/index.json" />
    <add key="nuget.org" value="https://api.nuget.org/v3/index.json" />
  </packageSources>
  <packageSourceCredentials>
    <github>
      <add key="Username" value="OWNER" />
      <add key="ClearTextPassword" value="%GITHUB_TOKEN%" />
    </github>
  </packageSourceCredentials>
</configuration>
```

Set the `GITHUB_TOKEN` environment variable in your CI pipeline.

## Troubleshooting

### 1. `McpAuthOptions.AuthServerUrl is required.`

**Cause:** The `AuthServerUrl` property was not set in the `AddMcpOAuth2` callback.

**Fix:** Set the Keycloak realm URL:

```csharp
builder.Services.AddMcpOAuth2(options =>
{
    options.AuthServerUrl = "https://auth.example.com/realms/my-realm";
});
```

### 2. `McpAuthOptions.Audience is required for token validation. DCR may have failed to set it.`

**Cause:** `DcrHostedService` failed to register a client at startup. This typically happens when Keycloak is unreachable or the Trusted Hosts policy is blocking anonymous DCR.

**Fix:** Verify that Keycloak is running and accessible at the configured `AuthServerUrl`. Ensure the Trusted Hosts policy has been removed from the realm's anonymous client registration endpoint. If using the provided scripts, run `keycloak-create-realm.sh` to provision the realm correctly.

### 3. `Authentication required. Provide a valid Bearer token.`

**Cause:** A `[McpAuthorize]` tool was called without an `Authorization: Bearer <token>` header in the HTTP request.

**Fix:** Obtain a token via DCR + `client_credentials` grant and include it in the request:

```bash
curl -X POST http://localhost:3000/ \
  -H "Authorization: Bearer $TOKEN" \
  -H "Content-Type: application/json" \
  ...
```

### 4. `Insufficient scope. Missing: X`

**Cause:** The JWT token does not contain the required scope. This happens when:
- The Keycloak client scope (e.g., `dice:roll`) is not configured as a default scope for the realm.
- The token request did not include the `scope` parameter.

**Fix:** In Keycloak Admin Console, verify that the scope is created as a Client Scope and added as a Default Scope for the realm. When requesting a token, explicitly include `scope=dice:roll` in the token request body.

### 5. 403 Forbidden on DCR Endpoint

**Cause:** Keycloak's Trusted Hosts policy is blocking anonymous client registration. By default, Keycloak only allows DCR from trusted hosts.

**Fix:** Remove the Trusted Hosts policy for anonymous registration:

```bash
# Get admin token
ADMIN_TOKEN=$(curl -s -X POST $KC_URL/realms/master/protocol/openid-connect/token \
  -d "client_id=admin-cli&username=admin&password=admin&grant_type=password" \
  | jq -r '.access_token')

# Find and delete the Trusted Hosts policy
POLICY_ID=$(curl -s -H "Authorization: Bearer $ADMIN_TOKEN" \
  "$KC_URL/admin/realms/$KC_REALM/components?type=org.keycloak.services.clientregistration.policy.ClientRegistrationPolicy" \
  | jq -r '.[] | select(.name=="Trusted Hosts" and .subType=="anonymous") | .id')

curl -X DELETE -H "Authorization: Bearer $ADMIN_TOKEN" \
  "$KC_URL/admin/realms/$KC_REALM/components/$POLICY_ID"
```

Or use the provided `keycloak-create-realm.sh` script which handles this automatically.

### 6. OIDC Discovery Failure / Connection Refused

**Cause:** `AuthServerUrl` points to an unreachable Keycloak instance. The JWT Bearer handler cannot fetch the OIDC discovery document at startup.

**Fix:**
- Verify the URL is correct (include the realm path, e.g., `/realms/my-realm`).
- Confirm Keycloak is running: `curl -sf $AUTH_SERVER_URL/.well-known/openid-configuration | jq .`
- Check that the realm exists in Keycloak.
- If running locally with Docker, ensure the container is started and port 8080 is mapped.

### 7. 401/403 on `dotnet nuget push`

**Cause:** The GitHub Personal Access Token is invalid, expired, or is a fine-grained PAT. GitHub Packages NuGet requires a **classic** PAT.

**Fix:** Create a classic PAT at [https://github.com/settings/tokens](https://github.com/settings/tokens) with the `write:packages` scope (for publishing) or `read:packages` scope (for consuming). Fine-grained tokens are not supported for NuGet operations.

## API Reference

All public types and members in the McpAuth library have XML documentation comments (`///`). Use IntelliSense in your IDE for inline documentation, or inspect the `McpAuth.xml` file included in the NuGet package.

Key entry points:

- **`AddMcpOAuth2(Action<McpAuthOptions>)`** -- registers all MCP OAuth2 services (JWT Bearer, MCP challenge scheme, DCR, authorization). Returns `IMcpOAuth2Builder` for fluent chaining.
- **`MapMcpOAuth2Metadata()`** -- wires authentication and authorization middleware. The `/.well-known/oauth-protected-resource` endpoint is served automatically.
- **`McpAuthorizeAttribute`** -- marks an MCP tool method as requiring authentication. Use `Scopes` to require specific OAuth scopes.
- **`McpAuthorizationFilter.Create()`** -- creates the MCP SDK filter delegate that enforces `[McpAuthorize]` in the tool filter pipeline.
- **`IMcpAuthContext`** -- injectable interface providing `IsAuthenticated`, `ClientId`, `Scopes`, and `HasScope()` for accessing the caller's auth state in tool methods.
