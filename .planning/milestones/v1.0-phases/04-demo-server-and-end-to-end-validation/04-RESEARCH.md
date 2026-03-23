# Phase 4: Demo Server and End-to-End Validation - Research

**Researched:** 2026-03-22
**Domain:** MCP Tool Implementation + Keycloak Scope Configuration + E2E OAuth2 Validation
**Confidence:** HIGH

## Summary

Phase 4 is the final integration phase. All auth infrastructure is complete (JWT validation, `[McpAuthorize]` attribute, `McpAuthorizationFilter`, DCR, `IMcpAuthContext` DI). The work is: (1) create a `DiceTools` class with two tool methods, (2) register it with `.WithTools<DiceTools>()` in `Program.cs`, (3) configure the `dice:roll` scope in Keycloak realm `mcp-dice`, and (4) validate the full OAuth2 flow end-to-end using curl/Insomnia.

The codebase is well-prepared. `Program.cs` already has the full auth pipeline wired (`AddMcpOAuth2`, `AddAuthorizationFilters`, `WithRequestFilters` with `McpAuthorizationFilter`). The only missing piece is tool registration via `.WithTools<DiceTools>()` and the tool class itself. This is straightforward implementation with no architectural unknowns.

**Primary recommendation:** Create `src/DiceServer/DiceTools.cs` with `[McpServerToolType]` class containing `roll_d6` (public) and `roll_xdy` (protected with `[McpAuthorize(Scopes = ["dice:roll"])]`), add `.WithTools<DiceTools>()` to the `AddMcpServer()` chain, configure `dice:roll` scope in Keycloak, and validate with curl scripts.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- **D-01:** roll_xdy returns JSON structured with `rolls` (array) and `total` (sum). Example: `{"rolls": [3, 1, 4], "total": 8}`.
- **D-02:** roll_d6 returns a simple integer (1-6), not structured JSON.
- **D-03:** roll_xdy uses `[McpAuthorize(Scopes = ["dice:roll"])]` -- requires valid token AND the scope `dice:roll`.
- **D-04:** `x` and `y` must be positive integers (> 0). Invalid values return standard MCP error.
- **D-05:** Maximum limits for `x` and `y` at Claude's discretion (prevent abuse like x=1000000).
- **D-06:** E2E validation via Insomnia or curl script (not a full MCP SDK client). Flow: obtain token from Keycloak, call roll_xdy with Bearer token, verify result.
- **D-07:** The scope `dice:roll` must be configured in the Keycloak realm `mcp-dice`.

### Claude's Discretion
- Maximum limits for `x` and `y`
- Class where tools are implemented (new file `DiceTools.cs` in DiceServer)
- Exact scope name in Keycloak (must match `dice:roll`)
- Exact error message format for invalid inputs

### Deferred Ideas (OUT OF SCOPE)
- Logging of who rolled dice (using `IMcpAuthContext.Subject`) -- backlog v2
- Additional tool requiring `subscriber` scope for Stripe role demo -- backlog v2
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| DEMO-01 | Public tool `roll_d6` that rolls 1d6 and returns result (1-6) | MCP SDK `[McpServerTool]` attribute pattern; no `[McpAuthorize]` needed; return simple integer per D-02 |
| DEMO-02 | Protected tool `roll_xdy` with parameters `x` (dice count) and `y` (faces), returns individual results and sum | `[McpServerTool]` + `[McpAuthorize(Scopes = ["dice:roll"])]`; JSON response with `rolls` array + `total` per D-01; input validation per D-04/D-05 |
| DEMO-03 | `roll_xdy` marked with `[McpAuthorize]` requiring valid token | `McpAuthorizeAttribute` already implemented; `McpAuthorizationFilter` already wired in Program.cs pipeline |
| DEMO-04 | Demo server starts and accepts connections from MCP-compatible clients | Add `.WithTools<DiceTools>()` to `AddMcpServer()` chain; server already configured for HTTP transport on port 3000 |
| DEMO-05 | Full E2E flow: client obtains token from Keycloak, calls roll_xdy with Bearer token, gets results | Keycloak `dice:roll` scope must be created in realm `mcp-dice`; curl script validates the flow |
</phase_requirements>

## Standard Stack

### Core (already in place)
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| ModelContextProtocol.AspNetCore | 1.1.0 | MCP server, tool registration, HTTP transport | Already referenced in DiceServer.csproj |
| McpAuth (project reference) | - | OAuth2 auth library (our deliverable) | Core library with all auth infrastructure |
| ASP.NET Core 9 | 9.0 | HTTP server | Already the runtime |

### No new packages needed
This phase adds no new NuGet dependencies. All required packages are already referenced. The work is purely application-level code (tool class + Keycloak config + validation scripts).

## Architecture Patterns

### Recommended Project Structure Change
```
src/DiceServer/
  Program.cs          # Add .WithTools<DiceTools>() to AddMcpServer() chain
  DiceTools.cs        # NEW: Two tool methods
  DiceServer.csproj   # No changes needed
  appsettings.json    # Possibly add dice:roll to ScopesSupported
```

### Pattern 1: MCP Tool Class with [McpServerToolType]
**What:** A class decorated with `[McpServerToolType]` containing methods decorated with `[McpServerTool]`. The MCP SDK discovers and registers all tool methods in the class.
**When to use:** Always for MCP tool registration.
**Example:**
```csharp
// Source: MCP C# SDK v1.1.0 docs + Phase 3 research verified pattern
using System.ComponentModel;
using McpAuth.Authorization;
using ModelContextProtocol.Server;

[McpServerToolType]
public static class DiceTools
{
    [McpServerTool, Description("Roll a single six-sided die")]
    public static int RollD6()
    {
        return Random.Shared.Next(1, 7);
    }

    [McpServerTool, Description("Roll x dice with y faces each")]
    [McpAuthorize(Scopes = ["dice:roll"])]
    public static string RollXdY(
        [Description("Number of dice to roll (1-100)")] int x,
        [Description("Number of faces per die (2-1000)")] int y)
    {
        // Input validation
        if (x < 1 || x > 100)
            throw new ArgumentOutOfRangeException(nameof(x), "x must be between 1 and 100");
        if (y < 2 || y > 1000)
            throw new ArgumentOutOfRangeException(nameof(y), "y must be between 2 and 1000");

        var rolls = Enumerable.Range(0, x)
            .Select(_ => Random.Shared.Next(1, y + 1))
            .ToArray();

        return JsonSerializer.Serialize(new { rolls, total = rolls.Sum() });
    }
}
```

### Pattern 2: Tool Registration in Program.cs
**What:** Add `.WithTools<DiceTools>()` to the existing `AddMcpServer()` chain.
**When to use:** Required to make tools discoverable.
**Example:**
```csharp
// Current Program.cs needs this ONE addition:
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<DiceTools>()  // <-- ADD THIS LINE
    .AddAuthorizationFilters()
    .WithRequestFilters(filters =>
    {
        filters.AddCallToolFilter(McpAuthorizationFilter.Create());
    });
```

### Pattern 3: MCP Tool Return Types
**What:** MCP tools can return `string`, `int`, or other primitives. The SDK wraps them in `TextContentBlock` automatically.
**When to use:** Understanding how return values map to MCP responses.
**Key detail:** When a tool returns `int`, the SDK converts it to a string in a `TextContentBlock`. When it returns `string`, it is used as-is. For `roll_xdy`, returning a JSON string (serialized manually) gives the client parseable structured data while staying within MCP's text content model.

### Pattern 4: Input Validation Error Handling
**What:** Throwing exceptions from tool methods produces MCP error responses with `IsError = true`.
**When to use:** For invalid input parameters.
**Key detail:** The MCP SDK catches exceptions thrown by tool methods and returns them as `CallToolResult` with `IsError = true` and the exception message as content. This is the standard pattern -- no need for manual `CallToolResult` construction in the tool method for validation errors.

### Anti-Patterns to Avoid
- **Returning CallToolResult directly from tools:** Tool methods should return simple types (string, int). The SDK handles wrapping. Only filters (like `McpAuthorizationFilter`) return `CallToolResult` directly.
- **Using instance methods when static suffices:** Both `roll_d6` and `roll_xdy` are stateless. Use `static` methods for clarity. If `IMcpAuthContext` injection is needed as a parameter, the SDK resolves it from DI automatically.
- **Hardcoding Keycloak URLs in tool code:** Tools should not reference auth infrastructure. The `[McpAuthorize]` attribute and filter handle all auth concerns.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Tool registration | Manual JSON-RPC handlers | `[McpServerToolType]` + `[McpServerTool]` + `.WithTools<T>()` | SDK handles discovery, parameter binding, response wrapping |
| Auth enforcement in tools | `if (!authenticated)` checks in tool body | `[McpAuthorize(Scopes = ["dice:roll"])]` attribute | Already implemented in Phase 3; filter pipeline handles it |
| JSON serialization of dice results | Manual string concatenation | `System.Text.Json.JsonSerializer.Serialize()` | Built-in, handles escaping, type-safe |
| Random number generation | Custom RNG | `Random.Shared.Next()` | Thread-safe, cryptographically sufficient for dice |

## Common Pitfalls

### Pitfall 1: Forgetting .WithTools<DiceTools>() in Program.cs
**What goes wrong:** Server starts but no tools are listed. Client connections succeed but `tools/list` returns empty.
**Why it happens:** The `AddMcpServer()` chain currently has no tool registration.
**How to avoid:** Add `.WithTools<DiceTools>()` to the chain. Verify with `tools/list` call.
**Warning signs:** Server starts without errors but clients see no available tools.

### Pitfall 2: Keycloak dice:roll Scope Not Created
**What goes wrong:** Token obtained from Keycloak does not include `dice:roll` scope. The `McpAuthorizationFilter` returns "Insufficient scope. Missing: dice:roll" even with a valid token.
**Why it happens:** Keycloak only includes scopes that exist as "Client Scopes" in the realm and are assigned to the client.
**How to avoid:** Create the `dice:roll` client scope in realm `mcp-dice` via Admin API, then assign it as an optional or default scope to the DCR-registered client (or configure it as a realm default scope so all clients get it).
**Warning signs:** Token's `scope` claim does not include `dice:roll`.

### Pitfall 3: roll_d6 Return Type Confusion
**What goes wrong:** Client receives unexpected format for dice result.
**Why it happens:** MCP SDK converts `int` return to string in TextContentBlock. Returning `5` becomes `"5"` in the MCP response, which is correct per D-02 (simple integer).
**How to avoid:** Return `int` directly. The SDK handles conversion. Do not wrap in JSON.

### Pitfall 4: roll_xdy Input Validation Limits Too Restrictive or Too Loose
**What goes wrong:** Either legitimate use cases are blocked, or server hangs generating millions of random numbers.
**Why it happens:** No input validation or extreme limits.
**How to avoid:** Reasonable limits: x max 100 (dice count), y max 1000 (faces). These are generous for any real use case while preventing resource exhaustion.
**Warning signs:** Server memory spike or timeout on large x values.

### Pitfall 5: ScopesSupported in McpAuthOptions Not Updated
**What goes wrong:** The `/.well-known/oauth-protected-resource` metadata advertises `["mcp:tools"]` instead of `["dice:roll"]`. MCP clients using auto-discovery may not request the correct scope.
**Why it happens:** `McpAuthOptions.ScopesSupported` defaults to `["mcp:tools"]` and is not updated in `Program.cs`.
**How to avoid:** Update the `AddMcpOAuth2` configuration to include `dice:roll` in `ScopesSupported`.

### Pitfall 6: DCR Client Not Assigned dice:roll Scope
**What goes wrong:** Even with the scope created in Keycloak, tokens requested by DCR-registered clients do not include it.
**Why it happens:** Keycloak requires client scopes to be explicitly assigned to clients (as default or optional scopes). DCR-registered clients only get realm default scopes automatically.
**How to avoid:** Make `dice:roll` a realm default scope in Keycloak, OR use the Admin API to assign it to the DCR-registered client after creation.

## Code Examples

### DiceTools Implementation
```csharp
// Source: Verified MCP SDK patterns from Phase 3 research + CONTEXT.md decisions
using System.ComponentModel;
using System.Text.Json;
using McpAuth.Authorization;
using ModelContextProtocol.Server;

[McpServerToolType]
public static class DiceTools
{
    [McpServerTool, Description("Roll a single six-sided die. Returns a number 1-6. No authentication required.")]
    public static int RollD6()
    {
        return Random.Shared.Next(1, 7);  // D-02: simple integer
    }

    [McpServerTool, Description("Roll x dice with y faces each. Returns individual rolls and total. Requires dice:roll scope.")]
    [McpAuthorize(Scopes = ["dice:roll"])]  // D-03: requires dice:roll scope
    public static string RollXdY(
        [Description("Number of dice to roll (1-100)")] int x,
        [Description("Number of faces per die (2-1000)")] int y)
    {
        // D-04: positive integers required
        if (x < 1 || x > 100)   // D-05: max limit prevents abuse
            throw new ArgumentOutOfRangeException(nameof(x), "x must be between 1 and 100");
        if (y < 2 || y > 1000)
            throw new ArgumentOutOfRangeException(nameof(y), "y must be between 2 and 1000");

        var rolls = Enumerable.Range(0, x)
            .Select(_ => Random.Shared.Next(1, y + 1))
            .ToArray();

        // D-01: structured JSON response
        return JsonSerializer.Serialize(new { rolls, total = rolls.Sum() });
    }
}
```

### Program.cs Update (single line addition)
```csharp
// Only change: add .WithTools<DiceTools>()
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<DiceTools>()  // NEW
    .AddAuthorizationFilters()
    .WithRequestFilters(filters =>
    {
        filters.AddCallToolFilter(McpAuthorizationFilter.Create());
    });
```

### Keycloak Scope Configuration (curl)
```bash
# 1. Get admin token
ADMIN_TOKEN=$(curl -s -X POST https://auth.aretaslab.tech/realms/master/protocol/openid-connect/token \
  -d "client_id=admin-cli&username=admin&password=<password>&grant_type=password" | jq -r '.access_token')

# 2. Create "dice:roll" client scope in mcp-dice realm
curl -s -X POST https://auth.aretaslab.tech/admin/realms/mcp-dice/client-scopes \
  -H "Authorization: Bearer $ADMIN_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "dice:roll",
    "protocol": "openid-connect",
    "attributes": {
      "include.in.token.scope": "true",
      "display.on.consent.screen": "true"
    }
  }'

# 3. Get the scope ID
SCOPE_ID=$(curl -s -H "Authorization: Bearer $ADMIN_TOKEN" \
  "https://auth.aretaslab.tech/admin/realms/mcp-dice/client-scopes" \
  | jq -r '.[] | select(.name=="dice:roll") | .id')

# 4. Make it a realm default scope (all clients get it automatically, including DCR clients)
curl -s -X PUT \
  "https://auth.aretaslab.tech/admin/realms/mcp-dice/default-default-client-scopes/$SCOPE_ID" \
  -H "Authorization: Bearer $ADMIN_TOKEN"
```

### E2E Validation Script (curl)
```bash
#!/bin/bash
# E2E validation: obtain token + call protected tool

# 1. Get token with dice:roll scope
# (Uses a test client -- either DCR-registered or manually created)
TOKEN=$(curl -s -X POST https://auth.aretaslab.tech/realms/mcp-dice/protocol/openid-connect/token \
  -d "client_id=<client_id>&client_secret=<secret>&grant_type=client_credentials&scope=dice:roll" \
  | jq -r '.access_token')

# 2. Initialize MCP session (Streamable HTTP)
# POST to / with JSON-RPC initialize
curl -s -X POST http://localhost:3000/ \
  -H "Content-Type: application/json" \
  -d '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26","capabilities":{},"clientInfo":{"name":"test","version":"1.0"}}}'

# 3. Call roll_d6 (public, no token needed)
curl -s -X POST http://localhost:3000/ \
  -H "Content-Type: application/json" \
  -d '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"RollD6","arguments":{}}}'

# 4. Call roll_xdy WITHOUT token (should fail with auth error)
curl -s -X POST http://localhost:3000/ \
  -H "Content-Type: application/json" \
  -d '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"RollXdY","arguments":{"x":2,"y":6}}}'

# 5. Call roll_xdy WITH token (should succeed)
curl -s -X POST http://localhost:3000/ \
  -H "Content-Type: application/json" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"RollXdY","arguments":{"x":2,"y":6}}}'
```

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xunit 2.9.2 |
| Config file | tests/McpAuth.Tests/McpAuth.Tests.csproj |
| Quick run command | `dotnet test tests/McpAuth.Tests --filter "Category=Phase4" --no-build -q` |
| Full suite command | `dotnet test tests/McpAuth.Tests -q` |

### Phase Requirements to Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| DEMO-01 | roll_d6 returns 1-6 without auth | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~DiceToolsTests.RollD6" -q` | No -- Wave 0 |
| DEMO-02 | roll_xdy returns {rolls, total} with valid params | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~DiceToolsTests.RollXdY" -q` | No -- Wave 0 |
| DEMO-02 | roll_xdy rejects invalid inputs (x<1, y<2, over limits) | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~DiceToolsTests.RollXdY_Invalid" -q` | No -- Wave 0 |
| DEMO-03 | roll_xdy requires valid token (already covered by McpAuthorizeFilterTests) | unit | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~McpAuthorizeFilterTests" -q` | Yes |
| DEMO-04 | Server starts and lists tools | integration | `dotnet test tests/McpAuth.Tests --filter "FullyQualifiedName~DiceServerIntegrationTests" -q` | No -- Wave 0 |
| DEMO-05 | Full E2E flow with real Keycloak | manual-only | curl script (requires running Keycloak + DiceServer) | N/A -- manual |

### Sampling Rate
- **Per task commit:** `dotnet test tests/McpAuth.Tests --filter "Category=Phase4" --no-build -q`
- **Per wave merge:** `dotnet test tests/McpAuth.Tests -q`
- **Phase gate:** Full suite green before `/gsd:verify-work`

### Wave 0 Gaps
- [ ] `tests/McpAuth.Tests/DiceToolsTests.cs` -- covers DEMO-01, DEMO-02 (unit tests for tool logic)
- [ ] `tests/McpAuth.Tests/DiceServerIntegrationTests.cs` -- covers DEMO-04 (WebApplicationFactory integration test verifying tools are listed)

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| Manual JSON-RPC tool handlers | `[McpServerTool]` + `.WithTools<T>()` | MCP C# SDK 1.0.0 (2025) | Zero boilerplate for tool registration |
| Global `RequireAuthorization()` on `MapMcp()` | Per-tool `[McpAuthorize]` via filter pipeline | Phase 3 of this project | Mixed public/protected tools on same server |

## Open Questions

1. **MCP Streamable HTTP session management for E2E curl testing**
   - What we know: MCP Streamable HTTP requires an `initialize` call before tool calls. The session ID may need to be tracked across requests.
   - What's unclear: Whether the current server implementation requires session cookies/headers for subsequent requests in the curl E2E script.
   - Recommendation: Test empirically during implementation. The MCP SDK may handle sessionless requests for simple tool calls.

2. **Keycloak admin credentials for production realm mcp-dice**
   - What we know: The realm `mcp-dice` exists at `auth.aretaslab.tech`. Admin credentials are needed for scope creation.
   - What's unclear: Whether the implementor has admin access or needs to use a service account.
   - Recommendation: Use the Keycloak Admin API with `admin-cli` client credentials grant from `master` realm.

## Sources

### Primary (HIGH confidence)
- `src/DiceServer/Program.cs` -- current server pipeline (verified by reading)
- `src/McpAuth/Authorization/McpAuthorizeAttribute.cs` -- attribute API (verified by reading)
- `src/McpAuth/Authorization/McpAuthorizationFilter.cs` -- filter logic (verified by reading)
- `src/McpAuth/Authorization/IMcpAuthContext.cs` -- DI interface (verified by reading)
- `.planning/phases/03-tool-level-authorization-and-dcr/03-RESEARCH.md` -- `[McpServerToolType]` + `.WithTools<T>()` pattern (verified in Phase 3)
- `.planning/research/ARCHITECTURE.md` -- tool registration patterns (verified)

### Secondary (MEDIUM confidence)
- MCP C# SDK tool parameter DI injection -- "Any parameter that can be satisfied by IServiceProvider will be resolved from IServiceProvider rather than from the argument collection" (from Phase 3 research, originally from SDK docs)
- Keycloak client scope creation via Admin API -- standard Keycloak Admin REST API pattern

### Tertiary (LOW confidence)
- MCP Streamable HTTP session handling for curl-based E2E testing -- needs empirical validation

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH -- no new dependencies, all packages already in place
- Architecture: HIGH -- patterns verified in Phase 3, tool class is straightforward
- Pitfalls: HIGH -- Keycloak scope configuration is the main risk, well-documented
- E2E validation: MEDIUM -- curl-based MCP testing may have session management nuances

**Research date:** 2026-03-22
**Valid until:** 2026-04-22 (stable -- no external dependency changes expected)
