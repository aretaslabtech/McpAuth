# Technology Stack

**Project:** MCP OAuth2 Library for C#
**Researched:** 2026-03-20

## Recommended Stack

### Core Framework

| Technology | Version | Purpose | Why | Confidence |
|------------|---------|---------|-----|------------|
| .NET 9 | 9.0 (current) | Runtime and SDK | .NET 9 is the current release (Nov 2024). The MCP C# SDK requires .NET 8+. Use 9.0 for the latest features (improved AOT, better perf). .NET 8 LTS is the fallback if stability is paramount, but 9 is fine for a library + demo. | HIGH |
| ASP.NET Core 9 | 9.0 | HTTP server for MCP Streamable HTTP transport | The official MCP C# auth sample uses ASP.NET Core's builder pattern with `WebApplication.CreateBuilder`. This is the idiomatic way to host an HTTP-based MCP server with auth. Minimal APIs keep boilerplate low. | HIGH |
| C# 13 | 13 | Language | Ships with .NET 9. Primary expressions, collection expressions, and other niceties reduce boilerplate in the library. | HIGH |

### MCP SDK

| Technology | NuGet Package | Purpose | Why | Confidence |
|------------|---------------|---------|-----|------------|
| Official MCP C# SDK | `ModelContextProtocol` | Core MCP protocol, tool registration, JSON-RPC | **Tier 1 official SDK** maintained under `github.com/modelcontextprotocol/csharp-sdk`. This is the canonical choice -- no community alternatives needed. Install with `--prerelease` flag as the SDK is still in preview. | HIGH |
| MCP ASP.NET Core integration | `ModelContextProtocol.AspNetCore` | HTTP transport, auth middleware, Protected Resource Metadata endpoints | Provides `AddMcpServer().WithHttpTransport()`, `MapMcp().RequireAuthorization()`, and the `AddMcp()` authentication extension that auto-serves `/.well-known/oauth-protected-resource`. This is the auth integration layer. | HIGH |
| .NET Generic Host | `Microsoft.Extensions.Hosting` | DI container, lifecycle management | Required by the MCP SDK for service registration. Standard .NET pattern. | HIGH |

**Key detail:** The SDK uses `--prerelease` because it is in active development. Version numbers will change. Pin to whatever is current at implementation time.

### Authentication and Authorization

| Technology | NuGet Package | Purpose | Why | Confidence |
|------------|---------------|---------|-----|------------|
| ASP.NET Core JWT Bearer | `Microsoft.AspNetCore.Authentication.JwtBearer` | Token validation | The official MCP C# auth sample uses JWT Bearer validation instead of token introspection. ASP.NET Core handles OIDC discovery, key rotation, and token validation natively. No need for IdentityModel or manual HTTP calls. | HIGH |
| MCP Auth scheme | `ModelContextProtocol.AspNetCore.Authentication` | MCP-specific auth challenge scheme | Provides `McpAuthenticationDefaults.AuthenticationScheme` for the `DefaultChallengeScheme`. This ensures the server returns proper `WWW-Authenticate: Bearer` headers with `resource_metadata` URI per the MCP spec (RFC 9728). | HIGH |

**What NOT to use:**

| Library | Why Not |
|---------|---------|
| `IdentityModel` | Unnecessary. ASP.NET Core's built-in JWT Bearer handler + OIDC discovery does everything needed. IdentityModel adds complexity without benefit here. |
| `Duende.IdentityServer` | This is an authorization *server* framework. We already have LogTo as the auth server. Completely wrong tool. |
| Token introspection via HTTP | The TypeScript/Python MCP samples use introspection because those ecosystems lack built-in JWT validation. C# has excellent built-in JWT validation via `Microsoft.IdentityModel.Tokens`. Use that instead -- it's faster (no network call per request) and the official C# sample demonstrates this pattern. |
| `Microsoft.Identity.Web` | Designed for Azure AD/Entra ID integration. LogTo is not Azure AD. Using this would fight the framework. |

### Authorization Server (LogTo)

| Technology | Version | Purpose | Why | Confidence |
|------------|---------|---------|-----|------------|
| LogTo | Local install | OAuth2/OIDC authorization server | Already deployed locally per project requirements. Supports OIDC Discovery at `<logto-url>/oidc/.well-known/openid-configuration`. | HIGH |

**LogTo OIDC Endpoints (standard pattern):**
- Discovery: `http://localhost:3001/oidc/.well-known/openid-configuration`
- Authorization: `http://localhost:3001/oidc/auth`
- Token: `http://localhost:3001/oidc/token`
- JWKS: `http://localhost:3001/oidc/jwks`
- Registration (DCR): Needs verification -- see Pitfalls section

**LogTo and Dynamic Client Registration (RFC 7591):** LOW confidence. LogTo's DCR support status needs to be verified at implementation time. LogTo follows OIDC standards and exposes a `registration_endpoint` in its discovery document if DCR is enabled. However, whether LogTo supports anonymous DCR (which MCP clients need) or only authenticated DCR is unclear from available documentation. This is a critical research gap -- see PITFALLS.md.

**Fallback if LogTo lacks DCR:** Implement a DCR proxy endpoint in the MCP server itself that receives registration requests from MCP clients and creates applications in LogTo via the LogTo Management API. This is a common pattern when the auth server doesn't natively support anonymous DCR.

### Supporting Libraries

| Library | NuGet Package | Purpose | When to Use | Confidence |
|---------|---------------|---------|-------------|------------|
| System.Text.Json | (built-in) | JSON serialization | Always. It is the default in ASP.NET Core and the MCP SDK. Do NOT add Newtonsoft.Json. | HIGH |
| Microsoft.IdentityModel.Tokens | (comes with JwtBearer) | Token validation parameters | Automatically pulled in by the JWT Bearer package. Used for `TokenValidationParameters` configuration. | HIGH |
| xUnit | `xunit` | Testing framework | Unit and integration tests for the library | HIGH |
| Moq or NSubstitute | `NSubstitute` | Mocking | Use NSubstitute -- simpler API, no castle proxy issues. For mocking HttpClient, auth services, etc. | MEDIUM |
| Verify | `Verify.Xunit` | Snapshot testing | Useful for testing JSON-RPC message serialization in the library | MEDIUM |

### Project Structure

| Project | Type | Purpose |
|---------|------|---------|
| `McpOAuth2.Core` | Class Library (netstandard2.0 + net9.0) | Reusable OAuth2 library -- the main deliverable |
| `McpOAuth2.AspNetCore` | Class Library (net9.0) | ASP.NET Core integration (middleware, DI extensions) |
| `McpOAuth2.Demo` | ASP.NET Core Web App (net9.0) | The dice MCP server demo |
| `McpOAuth2.Tests` | xUnit test project (net9.0) | Tests |

**Rationale for split:** The core library should be transport-agnostic where possible. The ASP.NET Core integration layer wires it into the HTTP pipeline. The demo project references both and serves as the validation target.

## Alternatives Considered

| Category | Recommended | Alternative | Why Not |
|----------|-------------|-------------|---------|
| MCP SDK | Official `ModelContextProtocol` | Build from scratch over JSON-RPC | The official SDK is Tier 1, actively maintained, and has ASP.NET Core auth integration built in. Rolling your own would be months of wasted effort. |
| HTTP Framework | ASP.NET Core Minimal APIs | Kestrel raw, Carter, gRPC | The MCP SDK's `WithHttpTransport()` integrates with ASP.NET Core's middleware pipeline. Fighting this would be counterproductive. |
| .NET Version | .NET 9 | .NET 8 LTS | Both work (SDK requires 8+). .NET 9 is current and the demo is not a long-lived production service. |
| Auth server | LogTo (given) | Keycloak | Keycloak is what the official MCP tutorial uses. If LogTo's DCR support proves insufficient, Keycloak is the proven fallback. |
| JSON | System.Text.Json | Newtonsoft.Json | System.Text.Json is the default for ASP.NET Core and the MCP SDK. Adding Newtonsoft would create serialization conflicts. |
| Token validation | JWT Bearer (local validation) | Token introspection (remote call) | Local JWT validation is faster, doesn't require storing server credentials, and is what the official C# MCP auth sample uses. |

## Installation

```bash
# Create solution
dotnet new sln -n McpOAuth2

# Core library
dotnet new classlib -n McpOAuth2.Core -f net9.0
dotnet sln add McpOAuth2.Core

# ASP.NET Core integration
dotnet new classlib -n McpOAuth2.AspNetCore -f net9.0
dotnet sln add McpOAuth2.AspNetCore

# Demo server
dotnet new web -n McpOAuth2.Demo -f net9.0
dotnet sln add McpOAuth2.Demo

# Tests
dotnet new xunit -n McpOAuth2.Tests -f net9.0
dotnet sln add McpOAuth2.Tests

# Core packages for Demo
cd McpOAuth2.Demo
dotnet add package ModelContextProtocol --prerelease
dotnet add package Microsoft.AspNetCore.Authentication.JwtBearer
dotnet add package Microsoft.Extensions.Hosting
cd ..

# Reference core library from demo
dotnet add McpOAuth2.Demo reference McpOAuth2.Core
dotnet add McpOAuth2.Demo reference McpOAuth2.AspNetCore
dotnet add McpOAuth2.AspNetCore reference McpOAuth2.Core

# Test dependencies
cd McpOAuth2.Tests
dotnet add package NSubstitute
dotnet add package Microsoft.AspNetCore.Mvc.Testing
dotnet add reference ../McpOAuth2.Core
dotnet add reference ../McpOAuth2.AspNetCore
dotnet add reference ../McpOAuth2.Demo
cd ..
```

## Key Code Pattern: MCP Server with Auth (from official docs)

The official MCP C# auth sample (`github.com/localden/min-cs-mcp-auth`) demonstrates this exact pattern:

```csharp
// Program.cs - Demo MCP server with OAuth2 protection
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.IdentityModel.Tokens;
using ModelContextProtocol.AspNetCore.Authentication;

var builder = WebApplication.CreateBuilder(args);

var serverUrl = "http://localhost:3000/";
var authorizationServerUrl = "http://localhost:3001/oidc/"; // LogTo

builder.Services.AddAuthentication(options =>
{
    options.DefaultChallengeScheme = McpAuthenticationDefaults.AuthenticationScheme;
    options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
})
.AddJwtBearer(options =>
{
    options.Authority = authorizationServerUrl;
    options.RequireHttpsMetadata = false; // localhost dev only
    options.TokenValidationParameters = new TokenValidationParameters
    {
        ValidIssuer = authorizationServerUrl,
        ValidAudiences = new[] { serverUrl.TrimEnd('/'), serverUrl },
    };
})
.AddMcp(options =>
{
    options.ResourceMetadata = new()
    {
        Resource = new Uri(serverUrl),
        AuthorizationServers = { new Uri(authorizationServerUrl) },
        ScopesSupported = ["mcp:tools"]
    };
});

builder.Services.AddAuthorization();
builder.Services.AddMcpServer()
    .WithTools<DiceTools>()  // Your tools here
    .WithHttpTransport();

var app = builder.Build();

app.UseAuthentication();
app.UseAuthorization();

app.MapMcp().RequireAuthorization();  // All MCP endpoints require auth

app.Run(serverUrl);
```

**For the public dice tool (no auth):** The library will need to implement selective authorization -- some tool invocations require auth, others don't. This is not shown in the official sample (which protects everything). This is a key feature the library must provide. Options:
1. Map two MCP endpoints: one public, one protected
2. Custom middleware that checks tool name before enforcing auth
3. Tool-level authorization attribute in the library

## Sources

- [MCP Official SDKs page](https://modelcontextprotocol.io/docs/sdk) - Confirms C# SDK is Tier 1 (HIGH confidence)
- [MCP Build Server tutorial - C# tab](https://modelcontextprotocol.io/docs/develop/build-server) - NuGet package name `ModelContextProtocol`, requires .NET 8+ (HIGH confidence)
- [MCP Authorization tutorial - C# tab](https://modelcontextprotocol.io/docs/tutorials/security/authorization) - Complete auth sample with ASP.NET Core JWT Bearer + MCP auth middleware (HIGH confidence)
- [Official C# MCP Auth sample](https://github.com/localden/min-cs-mcp-auth) - Referenced in official docs (HIGH confidence)
- [MCP Authorization specification](https://modelcontextprotocol.io/specification/draft/basic/authorization) - RFC 9728, RFC 7591, OAuth 2.1 flow (HIGH confidence)
- LogTo OIDC endpoints - Based on standard OIDC patterns, not directly verified (LOW confidence for DCR specifically)
