# Phase 1: Foundation and DCR Spike - Research

**Researched:** 2026-03-20
**Domain:** .NET 9 solution scaffolding, MCP C# SDK setup, LogTo DCR investigation
**Confidence:** HIGH

## Summary

Phase 1 is a scaffolding + spike phase: create a compilable .NET 9 solution with three projects (McpAuth library, DiceServer demo, McpAuth.Tests) and answer definitively whether LogTo supports anonymous DCR (RFC 7591).

The MCP C# SDK has reached stable v1.1.0 (released 2026-03-06), meaning the `--prerelease` flag mentioned in CLAUDE.md is no longer needed. The SDK supports netstandard2.0+ and net8.0+, making it compatible with the multi-targeted McpAuth library (netstandard2.0;net9.0).

Regarding LogTo DCR: research strongly indicates LogTo does NOT enable anonymous DCR. LogTo is built on `node-oidc-provider`, and its source code (`packages/core/src/oidc/init.ts`) does not enable the `features.registration` option. The OIDC discovery blog post from LogTo does not list `registration_endpoint` among the standard fields. The spike must confirm this with a real HTTP request, but the planner should expect the result to be "NO -- use Management API or manual registration as alternative."

**Primary recommendation:** Scaffold the three-project solution with stable MCP SDK v1.1.0 (no prerelease), and structure the DCR spike to confirm the expected negative result while documenting the Management API alternative.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- **D-01:** La solucion tiene 3 proyectos: `McpAuth` (libreria, netstandard2.0+net9.0), `DiceServer` (demo ASP.NET Core 9), `McpAuth.Tests` (xUnit, net9.0)
- **D-02:** Se descarta el split 4-proyectos (Core/AspNetCore/Demo/Tests) -- dos proyectos de libreria es over-engineering para v1
- **D-03:** El archivo de solucion `.sln` va en la raiz del repositorio
- **D-04:** El spike es un documento `.md` (no un script ni codigo): `docs/spikes/dcr-logto-spike.md`
- **D-05:** El documento incluye los comandos cURL exactos y las respuestas reales obtenidas de `https://auth.aretaslab.tech/oidc/reg`
- **D-06:** La evidencia minima es: peticion POST al endpoint DCR con body minimo RFC 7591, y la respuesta completa (exito o error). Si hay error, documentar que requiere LogTo.
- **D-07:** El documento concluye con una decision explicita: "Soporta DCR anonimo: SI/NO" y la estrategia para Phase 3
- **D-08:** El endpoint base de OIDC es `https://auth.aretaslab.tech` (no `http://localhost:3001`)
- **D-09:** Discovery: `https://auth.aretaslab.tech/oidc/.well-known/openid-configuration`
- **D-10:** DCR: `https://auth.aretaslab.tech/oidc/reg`
- **D-11:** JWKS: `https://auth.aretaslab.tech/oidc/jwks`
- **D-12:** LogTo esta detras de reverse proxy (TRUST_PROXY_HEADER=1)

### Claude's Discretion
- Naming de namespaces dentro de `McpAuth` y `DiceServer`
- Version exacta del prerelease de `ModelContextProtocol` a usar (la mas reciente disponible)
- Contenido del `Program.cs` placeholder en DiceServer (basta con que compile y arranque)
- Estructura interna de `docs/spikes/`

### Deferred Ideas (OUT OF SCOPE)
- Ninguna -- la discusion se mantuvo dentro del scope de Phase 1
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| INFRA-01 | La solucion esta estructurada como dos proyectos: libreria (`McpAuth`) y demo server (`DiceServer`) | Three projects per D-01 (McpAuth, DiceServer, McpAuth.Tests). Standard `dotnet new` scaffolding with multi-targeting for library. |
| INFRA-02 | El proyecto usa .NET 9 como target framework | .NET 9.0 is current. McpAuth targets `netstandard2.0;net9.0`, DiceServer and Tests target `net9.0`. |
| INFRA-03 | La libreria referencia `ModelContextProtocol` y `ModelContextProtocol.AspNetCore` (NuGet prerelease) | SDK is now stable at v1.1.0 (2026-03-06). No prerelease flag needed. Both packages available on NuGet. |
| DCR-01 | Se realiza un spike inicial para verificar si LogTo soporta DCR anonimo (RFC 7591) | LogTo source code does not enable `features.registration` in node-oidc-provider. Spike must confirm with real request to `https://auth.aretaslab.tech/oidc/reg`. Management API is the documented alternative. |
</phase_requirements>

## Standard Stack

### Core

| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| .NET SDK | 9.0 | Runtime and build tooling | Current .NET release. MCP SDK requires 8+. |
| ModelContextProtocol | 1.1.0 (stable) | MCP protocol, tool registration, JSON-RPC | Tier 1 official SDK. No longer requires --prerelease. |
| ModelContextProtocol.AspNetCore | 1.1.0 (stable) | HTTP transport, auth middleware | Companion package for ASP.NET Core MCP servers. |
| xUnit | 2.9.3 | Test framework | Standard .NET test framework. |

**Version note:** CLAUDE.md references `--prerelease` flag for the MCP SDK. This is now outdated -- v1.1.0 is a stable release as of 2026-03-06. Install without the prerelease flag.

### Supporting

| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| Microsoft.NET.Test.Sdk | latest | Test host | Required by xUnit to run tests |
| xunit.runner.visualstudio | latest | Test runner | Required for `dotnet test` execution |
| coverlet.collector | latest | Code coverage | Optional, scaffolded by `dotnet new xunit` |

### Alternatives Considered

| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| xUnit 2.9.3 | NUnit/MSTest | xUnit is the most common in OSS .NET projects. Already decided in CLAUDE.md. |
| netstandard2.0+net9.0 multi-target | net9.0 only | Multi-targeting gives broader compatibility but adds complexity. Decision D-01 locks this. |

**Installation:**
```bash
# Create solution
dotnet new sln -n McpOAuth2

# McpAuth library (multi-targeted)
dotnet new classlib -n McpAuth -o src/McpAuth
# Then manually edit .csproj to set <TargetFrameworks>netstandard2.0;net9.0</TargetFrameworks>

# DiceServer demo
dotnet new web -n DiceServer -o src/DiceServer

# Tests
dotnet new xunit -n McpAuth.Tests -o tests/McpAuth.Tests

# Add projects to solution
dotnet sln add src/McpAuth/McpAuth.csproj
dotnet sln add src/DiceServer/DiceServer.csproj
dotnet sln add tests/McpAuth.Tests/McpAuth.Tests.csproj

# Add NuGet packages to McpAuth
dotnet add src/McpAuth/McpAuth.csproj package ModelContextProtocol
dotnet add src/McpAuth/McpAuth.csproj package ModelContextProtocol.AspNetCore

# Add project references
dotnet add src/DiceServer/DiceServer.csproj reference src/McpAuth/McpAuth.csproj
dotnet add tests/McpAuth.Tests/McpAuth.Tests.csproj reference src/McpAuth/McpAuth.csproj
```

## Architecture Patterns

### Recommended Project Structure
```
McpOAuth2.sln                    # Solution file at repo root (D-03)
src/
  McpAuth/
    McpAuth.csproj               # netstandard2.0;net9.0
  DiceServer/
    DiceServer.csproj            # net9.0
    Program.cs                   # Minimal placeholder
tests/
  McpAuth.Tests/
    McpAuth.Tests.csproj         # net9.0, references McpAuth
docs/
  spikes/
    dcr-logto-spike.md           # DCR spike document (D-04)
```

### Pattern 1: Multi-Targeted Class Library
**What:** McpAuth targets both netstandard2.0 and net9.0 to maximize compatibility while having access to modern APIs.
**When to use:** When the library needs to be consumable by older .NET runtimes but benefit from net9.0 features.
**Example:**
```xml
<!-- McpAuth.csproj -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>netstandard2.0;net9.0</TargetFrameworks>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <LangVersion>latest</LangVersion>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="ModelContextProtocol" Version="1.1.0" />
  </ItemGroup>

  <!-- AspNetCore package only for net9.0 target -->
  <ItemGroup Condition="'$(TargetFramework)' == 'net9.0'">
    <PackageReference Include="ModelContextProtocol.AspNetCore" Version="1.1.0" />
  </ItemGroup>
</Project>
```

**Important:** `ModelContextProtocol.AspNetCore` targets net8.0+ only (no netstandard2.0). It must be conditionally referenced for the net9.0 target only.

### Pattern 2: Minimal ASP.NET Core Placeholder
**What:** DiceServer starts as a minimal web app that compiles and runs.
**When to use:** Phase 1 -- placeholder that will be filled with MCP tools in later phases.
**Example:**
```csharp
// DiceServer/Program.cs
var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "DiceServer MCP Demo - Phase 1 placeholder");

app.Run();
```

### Pattern 3: DCR Spike Document Structure
**What:** A structured markdown document capturing the DCR investigation results.
**Template:**
```markdown
# DCR Spike: LogTo Anonymous Dynamic Client Registration

## Objective
Determine if LogTo supports anonymous DCR (RFC 7591).

## Background
[Brief on RFC 7591 and MCP spec requirement]

## Evidence

### 1. OIDC Discovery Check
Command: curl https://auth.aretaslab.tech/oidc/.well-known/openid-configuration
Response: [full JSON]
Analysis: [Does registration_endpoint appear?]

### 2. DCR Request
Command: curl -X POST https://auth.aretaslab.tech/oidc/reg ...
Response: [full response]
Analysis: [Success or error details]

## Conclusion
Supports anonymous DCR: YES/NO

## Strategy for Phase 3
[If NO: Management API approach or manual registration]
```

### Anti-Patterns to Avoid
- **Putting auth logic in Phase 1:** This phase is scaffolding only. No JWT validation, no middleware, no auth configuration.
- **Hardcoding LogTo URLs in code:** Phase 1 code should not reference LogTo at all. Only the spike document uses those URLs.
- **Using --prerelease flag:** The SDK is now stable. Using prerelease would pin to an older preview version.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Solution/project scaffolding | Manual .csproj files | `dotnet new` CLI templates | Templates handle SDK references, implicit usings, nullable context correctly |
| Test project setup | Manual test infrastructure | `dotnet new xunit` | Sets up runner, SDK reference, and correct package versions |
| Multi-targeting | Manual conditional compilation | `<TargetFrameworks>` MSBuild property | MSBuild handles the complexity of building for multiple targets |

## Common Pitfalls

### Pitfall 1: ModelContextProtocol.AspNetCore on netstandard2.0
**What goes wrong:** Adding `ModelContextProtocol.AspNetCore` to a netstandard2.0-targeted project causes build failure because it requires net8.0+.
**Why it happens:** The library project multi-targets netstandard2.0;net9.0 but AspNetCore package only supports net8.0+.
**How to avoid:** Use `Condition="'$(TargetFramework)' == 'net9.0'"` on the PackageReference.
**Warning signs:** Build error mentioning incompatible target framework.

### Pitfall 2: Using --prerelease When Not Needed
**What goes wrong:** `dotnet add package ModelContextProtocol --prerelease` may install an older preview version (e.g., 0.4.1-preview.1) instead of the stable 1.1.0.
**Why it happens:** CLAUDE.md was written when the SDK was in preview. It reached v1.0.0 on 2026-02-25.
**How to avoid:** Use `dotnet add package ModelContextProtocol` without `--prerelease`, or specify version explicitly: `--version 1.1.0`.
**Warning signs:** Package version starts with 0.x or contains "-preview".

### Pitfall 3: LogTo DCR Endpoint Returns 404 Not "Unsupported"
**What goes wrong:** Assuming that a 404 from `https://auth.aretaslab.tech/oidc/reg` means the endpoint is misconfigured rather than DCR being disabled.
**Why it happens:** LogTo (built on node-oidc-provider) does not enable `features.registration` by default. When disabled, the endpoint simply does not exist.
**How to avoid:** Document the 404 or error response as evidence that DCR is not enabled. Check the OIDC discovery document first for the `registration_endpoint` field.
**Warning signs:** 404 Not Found or missing `registration_endpoint` in discovery.

### Pitfall 4: Forgetting Project References
**What goes wrong:** DiceServer or Tests compile but cannot use types from McpAuth.
**Why it happens:** Missing `dotnet add reference` after creating projects.
**How to avoid:** Always add project references: DiceServer references McpAuth, McpAuth.Tests references McpAuth.

### Pitfall 5: Empty xUnit Project Warnings
**What goes wrong:** `dotnet test` shows warnings about no tests found.
**Why it happens:** Phase 1 scaffolds the test project but does not add any tests.
**How to avoid:** This is expected and acceptable in Phase 1. The project must compile; zero tests is fine. Optionally add a single placeholder test.

## Code Examples

### Multi-Targeted Library .csproj
```xml
<!-- Source: Microsoft Learn - Target frameworks in SDK-style projects -->
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <TargetFrameworks>netstandard2.0;net9.0</TargetFrameworks>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <LangVersion>latest</LangVersion>
    <RootNamespace>McpAuth</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="ModelContextProtocol" Version="1.1.0" />
  </ItemGroup>

  <ItemGroup Condition="'$(TargetFramework)' == 'net9.0'">
    <PackageReference Include="ModelContextProtocol.AspNetCore" Version="1.1.0" />
  </ItemGroup>
</Project>
```

### DiceServer Minimal .csproj
```xml
<Project Sdk="Microsoft.NET.Sdk.Web">
  <PropertyGroup>
    <TargetFramework>net9.0</TargetFramework>
    <ImplicitUsings>enable</ImplicitUsings>
    <Nullable>enable</Nullable>
    <RootNamespace>DiceServer</RootNamespace>
  </PropertyGroup>

  <ItemGroup>
    <ProjectReference Include="..\McpAuth\McpAuth.csproj" />
  </ItemGroup>
</Project>
```

### DCR Spike cURL Commands
```bash
# Step 1: Check OIDC Discovery for registration_endpoint
curl -s https://auth.aretaslab.tech/oidc/.well-known/openid-configuration | jq .

# Step 2: Attempt anonymous DCR per RFC 7591
curl -s -X POST https://auth.aretaslab.tech/oidc/reg \
  -H "Content-Type: application/json" \
  -d '{
    "client_name": "MCP Dice Server Test",
    "redirect_uris": ["http://localhost:3000/callback"],
    "grant_types": ["authorization_code"],
    "response_types": ["code"],
    "token_endpoint_auth_method": "none"
  }'
```

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| MCP SDK preview packages (`--prerelease`) | MCP SDK stable v1.1.0 | 2026-02-25 (v1.0.0) | No prerelease flag needed. Stable API surface. |
| `McpAuthenticationDefaults.AuthenticationScheme` | Standard ASP.NET Core `[Authorize]` + `AddAuthorizationFilters()` | v1.0.0+ | SDK v1.0+ uses standard ASP.NET Core auth patterns with `AddAuthorizationFilters()` extension. |

**Deprecated/outdated:**
- `--prerelease` flag for MCP SDK NuGet install: no longer needed since v1.0.0 (2026-02-25)
- The 4-project split (McpOAuth2.Core/McpOAuth2.AspNetCore/McpOAuth2.Demo/McpOAuth2.Tests) from CLAUDE.md: replaced by 3-project structure per user decision D-02

## DCR Investigation Summary

### What We Know (HIGH confidence)
- LogTo is built on `node-oidc-provider` (panva/node-oidc-provider)
- LogTo's OIDC provider initialization (`packages/core/src/oidc/init.ts`) does NOT enable `features.registration`
- When `features.registration` is disabled in node-oidc-provider, the `/oidc/reg` endpoint does not exist
- LogTo's blog post on OIDC configuration does not list `registration_endpoint` among supported fields
- LogTo has a Management API (`/api/applications`) that can programmatically create applications
- The Management API requires M2M authentication (client_credentials grant with a pre-registered M2M app)

### What the Spike Must Confirm (MEDIUM confidence -- needs real evidence)
1. Whether `registration_endpoint` appears in `https://auth.aretaslab.tech/oidc/.well-known/openid-configuration`
2. What response `POST https://auth.aretaslab.tech/oidc/reg` returns (expected: 404 or 405)
3. If DCR fails, confirm the Management API alternative is accessible

### MCP Spec Context
- MCP spec says servers "SHOULD" support DCR (RFC 7591) -- it is strongly recommended but not mandatory
- When DCR is not supported, MCP spec says servers must "provide alternative ways to obtain a client ID"
- Alternatives: hardcoded client_id, user-facing registration UI, or programmatic registration via Management API
- For Phase 3 (DCR-02/03/04), the alternative strategy will likely be: use LogTo Management API to register clients programmatically, or document manual registration through LogTo Admin Console

## Open Questions

1. **LogTo Management API accessibility from MCP server**
   - What we know: Management API exists at `https://auth.aretaslab.tech/api/applications` and requires M2M auth
   - What's unclear: Whether an M2M application is already configured for this purpose
   - Recommendation: Phase 1 spike should note whether Management API is reachable; Phase 3 will implement the alternative strategy

2. **ModelContextProtocol v1.1.0 netstandard2.0 compatibility details**
   - What we know: NuGet page says it supports netstandard2.0
   - What's unclear: Which features are available under netstandard2.0 vs net9.0 (AspNetCore is net8.0+ only)
   - Recommendation: Build will validate. If netstandard2.0 causes issues, fall back to net9.0-only for the library.

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xUnit 2.9.3 |
| Config file | none -- `dotnet new xunit` sets up the project; no separate config file needed |
| Quick run command | `dotnet test tests/McpAuth.Tests/McpAuth.Tests.csproj` |
| Full suite command | `dotnet test` (runs all test projects in solution) |

### Phase Requirements -> Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| INFRA-01 | Solution has 3 projects that compile | smoke | `dotnet build McpOAuth2.sln` | N/A (build command) |
| INFRA-02 | Projects target .NET 9 | smoke | `dotnet build McpOAuth2.sln` | N/A (build command) |
| INFRA-03 | McpAuth references MCP SDK packages | smoke | `dotnet build src/McpAuth/McpAuth.csproj` | N/A (build command) |
| DCR-01 | Spike document exists with evidence | manual-only | N/A -- human reviews `docs/spikes/dcr-logto-spike.md` | N/A |

### Sampling Rate
- **Per task commit:** `dotnet build McpOAuth2.sln`
- **Per wave merge:** `dotnet build McpOAuth2.sln && dotnet test`
- **Phase gate:** Solution builds cleanly + spike document exists with real evidence

### Wave 0 Gaps
- None -- Phase 1 scaffolds the test project itself. No pre-existing test infrastructure to prepare. The test project will be created as part of INFRA-01.

## Sources

### Primary (HIGH confidence)
- [NuGet: ModelContextProtocol 1.1.0](https://www.nuget.org/packages/ModelContextProtocol/) - Verified stable v1.1.0, released 2026-03-06, supports netstandard2.0+net8.0+
- [NuGet: ModelContextProtocol.AspNetCore 1.1.0](https://www.nuget.org/packages/ModelContextProtocol.AspNetCore/) - Verified stable v1.1.0, targets net8.0+
- [MCP C# SDK GitHub Releases](https://github.com/modelcontextprotocol/csharp-sdk/releases) - Full version history from preview to stable
- [MCP Authorization Specification (2025-03-26)](https://modelcontextprotocol.io/specification/2025-03-26/basic/authorization) - DCR is SHOULD, not MUST; alternatives documented
- [Microsoft Learn: Target frameworks](https://learn.microsoft.com/en-us/dotnet/standard/frameworks) - Multi-targeting with TargetFrameworks property

### Secondary (MEDIUM confidence)
- [DeepWiki: MCP C# SDK Auth](https://deepwiki.com/modelcontextprotocol/csharp-sdk/2.6-authentication-and-security) - AddAuthorizationFilters() pattern for v1.0+
- [LogTo Management API docs](https://docs.logto.io/integrate-logto/interact-with-management-api) - Programmatic application creation via `/api/applications`
- [LogTo OIDC Configuration blog](https://blog.logto.io/exploring-oidc-configuration) - Does NOT list registration_endpoint

### Tertiary (LOW confidence)
- [LogTo init.ts on GitHub](https://github.com/logto-io/logto/blob/master/packages/core/src/oidc/init.ts) - Source code analysis suggests features.registration is NOT enabled (needs confirmation via real HTTP request)

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH - NuGet versions verified directly, SDK is stable
- Architecture: HIGH - Standard .NET scaffolding patterns, well-documented
- DCR investigation: MEDIUM - Source code analysis strongly suggests no DCR, but spike must confirm with real request
- Pitfalls: HIGH - Based on verified version differences and framework constraints

**Research date:** 2026-03-20
**Valid until:** 2026-04-20 (stable domain, 30 days)
