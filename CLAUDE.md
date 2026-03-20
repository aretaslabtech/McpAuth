<!-- GSD:project-start source:PROJECT.md -->
## Project

**MCP OAuth2 Library para C#**

Librería C# reutilizable que implementa el estándar OAuth2 de Model Context Protocol (MCP), incluyendo registro dinámico de clientes (RFC 7591). El objetivo es encapsular toda la complejidad del flujo OAuth2 de MCP una sola vez, para que futuros servidores MCP solo tengan que referenciar la librería y declarar qué tools son protegidas. Como proyecto de demostración, incluye un servidor MCP con dos tools de dados: una pública (1d6) y una protegida (XdY).

**Core Value:** Un desarrollador que crea un nuevo servidor MCP solo tiene que preocuparse por la lógica de sus tools — la autenticación OAuth2 completa ya está resuelta en la librería.

### Constraints

- **Auth server**: Keycloak — reemplaza a LogTo (que no soporta DCR anónimo). Dev y producción usan el mismo servidor. Docker: `quay.io/keycloak/keycloak:latest`. Inicio rápido dev: `start-dev`. **Gotcha crítico:** la política "Trusted Hosts" bloquea DCR anónimo por defecto — debe eliminarse vía Admin API al provisionar el realm.
- **Estándar**: Debe seguir la especificación MCP OAuth2 (no inventar flows propios)
- **Reutilizable**: La librería debe ser usable en cualquier servidor MCP futuro con mínima configuración
<!-- GSD:project-end -->

<!-- GSD:stack-start source:research/STACK.md -->
## Technology Stack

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
### Authentication and Authorization
| Technology | NuGet Package | Purpose | Why | Confidence |
|------------|---------------|---------|-----|------------|
| ASP.NET Core JWT Bearer | `Microsoft.AspNetCore.Authentication.JwtBearer` | Token validation | The official MCP C# auth sample uses JWT Bearer validation instead of token introspection. ASP.NET Core handles OIDC discovery, key rotation, and token validation natively. No need for IdentityModel or manual HTTP calls. | HIGH |
| MCP Auth scheme | `ModelContextProtocol.AspNetCore.Authentication` | MCP-specific auth challenge scheme | Provides `McpAuthenticationDefaults.AuthenticationScheme` for the `DefaultChallengeScheme`. This ensures the server returns proper `WWW-Authenticate: Bearer` headers with `resource_metadata` URI per the MCP spec (RFC 9728). | HIGH |
| Library | Why Not |
|---------|---------|
| `IdentityModel` | Unnecessary. ASP.NET Core's built-in JWT Bearer handler + OIDC discovery does everything needed. IdentityModel adds complexity without benefit here. |
| `Duende.IdentityServer` | This is an authorization *server* framework. We already have Keycloak as the auth server. Completely wrong tool. |
| Token introspection via HTTP | The TypeScript/Python MCP samples use introspection because those ecosystems lack built-in JWT validation. C# has excellent built-in JWT validation via `Microsoft.IdentityModel.Tokens`. Use that instead -- it's faster (no network call per request) and the official C# sample demonstrates this pattern. |
| `Microsoft.Identity.Web` | Designed for Azure AD/Entra ID integration. LogTo is not Azure AD. Using this would fight the framework. |
### Authorization Server (Keycloak)
| Technology | Version | Purpose | Why | Confidence |
|------------|---------|---------|-----|------------|
| Keycloak | latest | OAuth2/OIDC authorization server | Soporta DCR anónimo (RFC 7591), JWT Bearer nativo, Admin REST API madura para sincronizar estado de suscripción Stripe. Usado en dev y producción — un solo sistema. | HIGH |

**Docker (dev):**
```bash
docker run -d -p 8080:8080 \
  -e KC_BOOTSTRAP_ADMIN_USERNAME=admin \
  -e KC_BOOTSTRAP_ADMIN_PASSWORD=admin \
  quay.io/keycloak/keycloak:latest start-dev
```

**Endpoints (realm `master` en dev local):**
- Discovery: `http://localhost:8080/realms/master/.well-known/openid-configuration`
- Authorization: `http://localhost:8080/realms/master/protocol/openid-connect/auth`
- Token: `http://localhost:8080/realms/master/protocol/openid-connect/token`
- JWKS: `http://localhost:8080/realms/master/protocol/openid-connect/certs`
- DCR: `http://localhost:8080/realms/master/clients-registrations/openid-connect`
- Admin API: `http://localhost:8080/admin/realms/master`

**Setup obligatorio post-arranque:** eliminar la política "Trusted Hosts" del endpoint de registro anónimo:
```bash
# 1. Obtener admin token
ADMIN_TOKEN=$(curl -s -X POST http://localhost:8080/realms/master/protocol/openid-connect/token \
  -d "client_id=admin-cli&username=admin&password=admin&grant_type=password" | jq -r '.access_token')

# 2. Obtener ID de la política Trusted Hosts
POLICY_ID=$(curl -s -H "Authorization: Bearer $ADMIN_TOKEN" \
  "http://localhost:8080/admin/realms/master/components?type=org.keycloak.services.clientregistration.policy.ClientRegistrationPolicy" \
  | jq -r '.[] | select(.name=="Trusted Hosts" and .subType=="anonymous") | .id')

# 3. Eliminar la política
curl -X DELETE -H "Authorization: Bearer $ADMIN_TOKEN" \
  "http://localhost:8080/admin/realms/master/components/$POLICY_ID"
```

**Por qué se eligió Keycloak sobre las alternativas:**
- LogTo: no soporta DCR anónimo (RFC 7591) — confirmado en `docs/spikes/dcr-logto-spike.md`
- Casdoor: DCR funciona out-of-the-box pero demasiado nuevo para producción SaaS
- Keycloak: maduro, Admin API confiable para sync con Stripe webhooks (subscription → rol `subscriber`)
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
| `McpAuth` | Class Library (net9.0) | Reusable OAuth2 library -- the main deliverable |
| `DiceServer` | ASP.NET Core Web App (net9.0) | The dice MCP server demo |
| `McpAuth.Tests` | xUnit test project (net9.0) | Tests |
## Alternatives Considered
| Category | Recommended | Alternative | Why Not |
|----------|-------------|-------------|---------|
| MCP SDK | Official `ModelContextProtocol` | Build from scratch over JSON-RPC | The official SDK is Tier 1, actively maintained, and has ASP.NET Core auth integration built in. Rolling your own would be months of wasted effort. |
| HTTP Framework | ASP.NET Core Minimal APIs | Kestrel raw, Carter, gRPC | The MCP SDK's `WithHttpTransport()` integrates with ASP.NET Core's middleware pipeline. Fighting this would be counterproductive. |
| .NET Version | .NET 9 | .NET 8 LTS | Both work (SDK requires 8+). .NET 9 is current and the demo is not a long-lived production service. |
| Auth server | Keycloak | LogTo, Casdoor | LogTo no soporta DCR anónimo (spike Phase 1). Casdoor viable pero inmaduro para SaaS producción. Keycloak elegido para dev y prod. |
| JSON | System.Text.Json | Newtonsoft.Json | System.Text.Json is the default for ASP.NET Core and the MCP SDK. Adding Newtonsoft would create serialization conflicts. |
| Token validation | JWT Bearer (local validation) | Token introspection (remote call) | Local JWT validation is faster, doesn't require storing server credentials, and is what the official C# MCP auth sample uses. |
## Installation
# Create solution
# Core library
# ASP.NET Core integration
# Demo server
# Tests
# Core packages for Demo
# Reference core library from demo
# Test dependencies
## Key Code Pattern: MCP Server with Auth (from official docs)
## Sources
- [MCP Official SDKs page](https://modelcontextprotocol.io/docs/sdk) - Confirms C# SDK is Tier 1 (HIGH confidence)
- [MCP Build Server tutorial - C# tab](https://modelcontextprotocol.io/docs/develop/build-server) - NuGet package name `ModelContextProtocol`, requires .NET 8+ (HIGH confidence)
- [MCP Authorization tutorial - C# tab](https://modelcontextprotocol.io/docs/tutorials/security/authorization) - Complete auth sample with ASP.NET Core JWT Bearer + MCP auth middleware (HIGH confidence)
- [Official C# MCP Auth sample](https://github.com/localden/min-cs-mcp-auth) - Referenced in official docs (HIGH confidence)
- [MCP Authorization specification](https://modelcontextprotocol.io/specification/draft/basic/authorization) - RFC 9728, RFC 7591, OAuth 2.1 flow (HIGH confidence)
- Keycloak DCR spike - evidencia HTTP real en `docs/spikes/dcr-alternatives-spike.md` (HIGH confidence)
- LogTo DCR spike - confirmado NO soporta DCR en `docs/spikes/dcr-logto-spike.md`
<!-- GSD:stack-end -->

<!-- GSD:conventions-start source:CONVENTIONS.md -->
## Conventions

Conventions not yet established. Will populate as patterns emerge during development.
<!-- GSD:conventions-end -->

<!-- GSD:architecture-start source:ARCHITECTURE.md -->
## Architecture

Architecture not yet mapped. Follow existing patterns found in the codebase.
<!-- GSD:architecture-end -->

<!-- GSD:workflow-start source:GSD defaults -->
## GSD Workflow Enforcement

Before using Edit, Write, or other file-changing tools, start work through a GSD command so planning artifacts and execution context stay in sync.

Use these entry points:
- `/gsd:quick` for small fixes, doc updates, and ad-hoc tasks
- `/gsd:debug` for investigation and bug fixing
- `/gsd:execute-phase` for planned phase work

Do not make direct repo edits outside a GSD workflow unless the user explicitly asks to bypass it.
<!-- GSD:workflow-end -->



<!-- GSD:profile-start -->
## Developer Profile

> Profile not yet configured. Run `/gsd:profile-user` to generate your developer profile.
> This section is managed by `generate-claude-profile` -- do not edit manually.
<!-- GSD:profile-end -->
