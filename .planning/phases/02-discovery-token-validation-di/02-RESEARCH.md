# Phase 2: Discovery, Token Validation, and DI - Research

**Researched:** 2026-03-21
**Domain:** ASP.NET Core JWT Bearer authentication, MCP OAuth2 metadata, Keycloak integration, DI patterns
**Confidence:** HIGH

## Summary

Phase 2 implements the core authentication infrastructure for the McpAuth library: JWT token validation against Keycloak, OAuth2 Protected Resource Metadata (RFC 9728) endpoint via the MCP C# SDK, and a developer-friendly DI surface (`AddMcpOAuth2()` / `MapMcpOAuth2Metadata()`). The official MCP C# SDK (ModelContextProtocol.AspNetCore v1.1.0) provides built-in support for serving `/.well-known/oauth-protected-resource` through its `McpAuthenticationHandler` and the `AddMcp()` extension method. The library wraps this together with ASP.NET Core JWT Bearer validation into a single `AddMcpOAuth2()` call that configures both schemes correctly.

The official MCP authorization tutorial (modelcontextprotocol.io) provides a complete C# reference implementation using Keycloak as the auth server. The pattern is: `DefaultChallengeScheme = McpAuthenticationDefaults.AuthenticationScheme`, `DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme`, with `AddJwtBearer()` handling actual token validation and `AddMcp()` configuring the Protected Resource Metadata. The JWT Bearer handler uses `options.Authority` to auto-discover OIDC metadata (issuer, JWKS URI) from Keycloak's `/.well-known/openid-configuration` endpoint. Keycloak requires a provisioning step: delete the "Trusted Hosts" policy and create an audience mapper so tokens include the `aud` claim.

**Primary recommendation:** Implement `AddMcpOAuth2()` as a thin wrapper that calls `AddAuthentication()` + `AddJwtBearer()` + `AddMcp()` internally, following the exact pattern from the official MCP C# auth tutorial. The library hides the triple-scheme complexity behind a single DI call.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- **D-01:** Keycloak es el auth server. Casdoor descartado.
- **D-02:** Docker de Keycloak se anade al `docker-compose.yml` existente en `/Aretaslab/infra/`. No es un compose separado.
- **D-03:** El setup incluye un script de provisioning que elimina la politica "Trusted Hosts" y configura el audience mapper en el realm `master`.
- **D-04:** `AddMcpOAuth2(options => ...)` devuelve un builder fluent (`IMcpOAuth2Builder`) para encadenar extensiones futuras.
- **D-05:** La configuracion minima obligatoria son dos campos: `AuthServerUrl` (URL base de Keycloak, ej. `http://localhost:8080/realms/master`) y `Audience` (el `client_id` registrado por DCR).
- **D-06:** `app.MapMcpOAuth2Metadata()` se llama sobre `WebApplication` -- no sobre un grupo de rutas.
- **D-07:** La clase de opciones se llama `McpAuthOptions`.
- **D-08:** Validacion JWT local (sin token introspection). Se usa el handler nativo de ASP.NET Core JWT Bearer.
- **D-09:** El claim `aud` se valida contra el `client_id` del registro DCR (un solo string). Token sin `aud` -> rechazado.
- **D-10:** Keycloak no incluye `aud` en tokens de acceso por defecto -- el audience mapper se configura en el provisioning del realm.
- **D-11:** ClockSkew default: `TimeSpan.FromMinutes(1)`. Configurable en `McpAuthOptions`.
- **D-12:** ClockSkew aplica a `exp` y `nbf` (comportamiento estandar del JWT Bearer handler de .NET).
- **D-13:** Si un token esta expirado pero dentro del margen ClockSkew, se acepta **y** se loguea un warning mediante `ILogger`.
- **D-14:** Cache reactivo: las claves JWKS se recargan solo cuando una validacion falla por "clave no encontrada". No hay timer proactivo en background.
- **D-15:** El intervalo de cache es configurable en `McpAuthOptions` (nombre de propiedad a decidir por Claude).
- **D-16:** Se delega al handler nativo JWT Bearer (`AutomaticRefreshInterval` de `JwtBearerOptions`) -- sin `IConfigurationRetriever` propio.
- **D-17:** El servidor arranca aunque Keycloak este inaccesible al inicio. La validacion falla en runtime hasta que Keycloak este disponible, pero no bloquea el startup.
- **D-18 (contexto Phase 3):** Logica de suscripcion activa va en Phase 3 con `[McpAuthorize(Scope = "subscriber")]`.

### Claude's Discretion
- Nombre de la propiedad del intervalo de cache JWKS en `McpAuthOptions`
- Namespace interno de `McpAuth` para los tipos de DI (`McpAuth.Extensions`, `McpAuth.Configuration`, etc.)
- Mensaje exacto del warning de ClockSkew
- Estructura interna del builder fluent (`IMcpOAuth2Builder`)
- Nombre del script de provisioning de Keycloak

### Deferred Ideas (OUT OF SCOPE)
- Logica de "suscripcion activa" (rol/scope `subscriber`) -- Phase 3
- Persistencia automatica del `client_id` DCR y carga automatica en `McpAuthOptions.Audience` -- Phase 3
- Multiples authorization servers (multi-tenant) -- v2 backlog (ADV-01)
- Health check endpoint para verificar conectividad con Keycloak -- v2 backlog (ADV-04)
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| DISC-01 | Exponer `/.well-known/oauth-protected-resource` (RFC 9728) via `MapMcpOAuth2Metadata()` | MCP SDK `AddMcp()` + `McpAuthenticationHandler` auto-serve this endpoint. `MapMcpOAuth2Metadata()` wraps endpoint registration. |
| DISC-02 | El endpoint PRM incluye `authorization_server` apuntando a Keycloak | `ProtectedResourceMetadata.AuthorizationServers` list populated from `McpAuthOptions.AuthServerUrl`. |
| DISC-03 | Discovery automatico de metadatos del Authorization Server (RFC 8414) | JWT Bearer `options.Authority` auto-fetches `/.well-known/openid-configuration` from Keycloak, discovering token endpoint, JWKS URI, etc. |
| TOKEN-01 | Validacion JWT local usando JWKS del Authorization Server | JWT Bearer handler with `options.Authority` pointing to Keycloak realm. Fetches JWKS from discovery. |
| TOKEN-02 | Verificar `iss`, `aud`, `exp`, firma criptografica | `TokenValidationParameters`: `ValidateIssuer=true`, `ValidIssuer`, `ValidAudience`, `ValidateLifetime=true`, `ValidateIssuerSigningKey=true`. |
| TOKEN-03 | Validacion de `aud` obligatoria y explicita | Custom `AudienceValidator` delegate rejects tokens without `aud` claim. `ValidateAudience=true` + explicit check. |
| TOKEN-04 | ClockSkew configurable (no default 5 min) | `TokenValidationParameters.ClockSkew = TimeSpan.FromMinutes(1)` overrides .NET default of 5 min. Exposed via `McpAuthOptions.ClockSkew`. |
| TOKEN-05 | Cache JWKS con rotacion automatica | Delegated to JWT Bearer handler's `ConfigurationManager`. Reactive refresh via `AutomaticRefreshInterval`. |
| DI-01 | `AddMcpOAuth2(options => ...)` single DI call | Extension method on `IServiceCollection` returning `IMcpOAuth2Builder`. Internally calls `AddAuthentication()` + `AddJwtBearer()` + `AddMcp()`. |
| DI-02 | Configuracion minima: solo AuthServerUrl + Audience | `McpAuthOptions` with two required properties. Validation throws if either is null/empty. |
| DI-03 | `MapMcpOAuth2Metadata()` para registrar endpoints de discovery | Extension method on `WebApplication` that calls `app.UseAuthentication()`, `app.UseAuthorization()`, and maps the MCP endpoint. |
</phase_requirements>

## Standard Stack

### Core
| Library | Version | Purpose | Why Standard |
|---------|---------|---------|--------------|
| ModelContextProtocol | 1.1.0 | Core MCP protocol | Already in McpAuth.csproj. Tier 1 official SDK. |
| ModelContextProtocol.AspNetCore | 1.1.0 | HTTP transport + MCP auth middleware | Already in McpAuth.csproj (net9.0 target). Provides `AddMcp()`, `McpAuthenticationDefaults`, `ProtectedResourceMetadata`. |
| Microsoft.AspNetCore.Authentication.JwtBearer | 9.0.x (framework-provided) | JWT token validation | ASP.NET Core built-in. Handles OIDC discovery, JWKS fetch, token validation. The official MCP C# auth sample uses this. |

### Supporting
| Library | Version | Purpose | When to Use |
|---------|---------|---------|-------------|
| Microsoft.IdentityModel.Tokens | (transitive via JwtBearer) | TokenValidationParameters | Always -- configuring issuer, audience, clock skew, signing key validation. |
| Microsoft.Extensions.Logging.Abstractions | (framework-provided) | ILogger for ClockSkew warnings | Used in the McpAuth library for diagnostic logging. |
| xUnit | 2.9.2 | Testing framework | Already in McpAuth.Tests.csproj. Unit tests for token validation, DI registration. |
| Microsoft.AspNetCore.Mvc.Testing | 9.0.x | Integration test host | For testing the full middleware pipeline with `WebApplicationFactory`. |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| JWT Bearer (local validation) | Token introspection via HTTP | Introspection requires server credentials and a network call per request. Local JWT validation is faster and what the official C# MCP sample uses. Decision D-08 locks this. |
| Microsoft.Identity.Web | JwtBearer directly | Microsoft.Identity.Web is Entra ID-specific. Wrong for Keycloak. |
| IdentityModel (NuGet) | Built-in JWT Bearer | Unnecessary layer. ASP.NET Core handles everything natively. |

**Installation (DiceServer needs JwtBearer):**
```bash
dotnet add src/DiceServer/DiceServer.csproj package Microsoft.AspNetCore.Authentication.JwtBearer
```

Note: `McpAuth` library does NOT add JwtBearer as a direct NuGet reference -- it is framework-provided for ASP.NET Core apps. The library references `Microsoft.AspNetCore.Authentication.JwtBearer` via the `FrameworkReference` for `Microsoft.AspNetCore.App` (available in the net9.0 target of the library).

## Architecture Patterns

### Recommended Project Structure
```
src/McpAuth/
  McpAuthOptions.cs                           # Options POCO: AuthServerUrl, Audience, ClockSkew, JwksCacheInterval
  IMcpOAuth2Builder.cs                        # Fluent builder interface
  DependencyInjection/
    McpOAuth2Builder.cs                       # Builder implementation wrapping IServiceCollection
    McpOAuth2ServiceCollectionExtensions.cs   # AddMcpOAuth2() extension method
    McpOAuth2EndpointRouteBuilderExtensions.cs # MapMcpOAuth2Metadata() extension method
  Authentication/
    McpJwtBearerConfigurator.cs               # Configures JwtBearerOptions from McpAuthOptions
```

### Pattern 1: AddMcpOAuth2() Wrapping the MCP SDK Auth Chain

**What:** A single `AddMcpOAuth2()` extension method that internally registers three authentication schemes: the MCP challenge scheme, the JWT Bearer authenticate scheme, and the authorization services.

**When to use:** Always -- this IS the Phase 2 deliverable.

**Example:**
```csharp
// Source: Official MCP C# auth tutorial (modelcontextprotocol.io/docs/tutorials/security/authorization)
// Wrapped by AddMcpOAuth2()

public static IMcpOAuth2Builder AddMcpOAuth2(
    this IServiceCollection services,
    Action<McpAuthOptions> configureOptions)
{
    var options = new McpAuthOptions();
    configureOptions(options);
    options.Validate(); // Throws if AuthServerUrl or Audience is null

    services.AddAuthentication(authOptions =>
    {
        authOptions.DefaultChallengeScheme = McpAuthenticationDefaults.AuthenticationScheme;
        authOptions.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
    })
    .AddJwtBearer(jwtOptions =>
    {
        jwtOptions.Authority = options.AuthServerUrl;
        jwtOptions.RequireHttpsMetadata = false; // Dev default; production should be true
        jwtOptions.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = options.AuthServerUrl,
            ValidateAudience = true,
            ValidAudience = options.Audience,
            ValidateLifetime = true,
            ValidateIssuerSigningKey = true,
            ClockSkew = options.ClockSkew, // Default: 1 minute (not .NET's 5 min default)
            AudienceValidator = (audiences, securityToken, parameters) =>
            {
                // D-09: Reject tokens without aud claim entirely
                if (audiences == null || !audiences.Any()) return false;
                return audiences.Any(a =>
                    string.Equals(a.TrimEnd('/'), options.Audience.TrimEnd('/'),
                    StringComparison.OrdinalIgnoreCase));
            }
        };
        // D-16: JWKS cache interval delegated to JWT Bearer handler
        if (options.JwksCacheInterval.HasValue)
        {
            jwtOptions.AutomaticRefreshInterval = options.JwksCacheInterval.Value;
        }
        // D-13: Log warning on "just expired" tokens accepted within ClockSkew
        jwtOptions.Events = new JwtBearerEvents { /* ... */ };
    })
    .AddMcp(mcpOptions =>
    {
        mcpOptions.ResourceMetadata = new()
        {
            Resource = new Uri(options.ServerUrl ?? "http://localhost"),
            AuthorizationServers = { new Uri(options.AuthServerUrl) },
            ScopesSupported = options.ScopesSupported ?? ["mcp:tools"]
        };
    });

    services.AddAuthorization();

    return new McpOAuth2Builder(services);
}
```

### Pattern 2: MapMcpOAuth2Metadata() on WebApplication

**What:** Extension method on `WebApplication` that wires up the middleware pipeline.

**When to use:** Called in `Program.cs` after `builder.Build()`.

**Example:**
```csharp
public static WebApplication MapMcpOAuth2Metadata(this WebApplication app)
{
    app.UseAuthentication();
    app.UseAuthorization();
    // The MCP auth handler automatically serves /.well-known/oauth-protected-resource
    // No explicit endpoint mapping needed -- McpAuthenticationHandler handles it
    return app;
}
```

### Pattern 3: IMcpOAuth2Builder Fluent Interface

**What:** Builder returned by `AddMcpOAuth2()` that allows future extension chaining.

**When to use:** Phase 2 returns it; Phase 3 adds `.WithToolAuthorization()` etc.

**Example:**
```csharp
public interface IMcpOAuth2Builder
{
    IServiceCollection Services { get; }
}

internal class McpOAuth2Builder : IMcpOAuth2Builder
{
    public IServiceCollection Services { get; }
    public McpOAuth2Builder(IServiceCollection services) => Services = services;
}
```

### Pattern 4: McpAuthOptions Configuration Class

**What:** Options POCO with validation.

**Example:**
```csharp
public class McpAuthOptions
{
    /// <summary>
    /// Base URL of the Keycloak realm (e.g., "http://localhost:8080/realms/master").
    /// Used as JWT Authority for OIDC discovery and as the authorization_server in PRM.
    /// </summary>
    public string AuthServerUrl { get; set; } = null!;

    /// <summary>
    /// Expected audience claim in JWT tokens. Typically the client_id from DCR.
    /// Tokens without this audience are rejected.
    /// </summary>
    public string Audience { get; set; } = null!;

    /// <summary>
    /// URL of this MCP server. Used in Protected Resource Metadata.
    /// </summary>
    public string? ServerUrl { get; set; }

    /// <summary>
    /// Clock skew tolerance for token expiration validation.
    /// Default: 1 minute (overrides .NET's 5-minute default).
    /// </summary>
    public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Interval for automatic JWKS key refresh.
    /// Delegates to JwtBearerOptions.AutomaticRefreshInterval.
    /// Default: null (uses JWT Bearer handler default of 24 hours).
    /// </summary>
    public TimeSpan? JwksCacheInterval { get; set; }

    /// <summary>
    /// OAuth scopes supported by this server.
    /// Default: ["mcp:tools"]
    /// </summary>
    public List<string> ScopesSupported { get; set; } = ["mcp:tools"];

    /// <summary>
    /// Whether to require HTTPS for metadata endpoints.
    /// Default: false for dev, should be true in production.
    /// </summary>
    public bool RequireHttpsMetadata { get; set; } = false;

    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(AuthServerUrl))
            throw new InvalidOperationException("McpAuthOptions.AuthServerUrl is required.");
        if (string.IsNullOrWhiteSpace(Audience))
            throw new InvalidOperationException("McpAuthOptions.Audience is required.");
    }
}
```

### Anti-Patterns to Avoid
- **Registering JWT Bearer manually alongside AddMcpOAuth2:** The library registers JWT Bearer internally. If the consumer also calls `AddJwtBearer()`, it will conflict. Document this clearly.
- **Hardcoding Keycloak endpoints:** Use `Authority` for OIDC discovery. Never hardcode `/protocol/openid-connect/token` or `/protocol/openid-connect/certs` paths.
- **Using ValidateAudience=true without custom AudienceValidator:** The default .NET audience validator is lenient -- it passes tokens through even with no audience if `ValidAudiences` is empty. The custom `AudienceValidator` delegate is required to enforce D-09 (reject tokens without `aud`).
- **Calling UseAuthentication/UseAuthorization in consumer code alongside MapMcpOAuth2Metadata:** The library should handle middleware registration. Document that consumers should NOT call `UseAuthentication()` separately.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| OIDC discovery | Custom HTTP calls to `/.well-known/openid-configuration` | JWT Bearer handler `Authority` property | The handler fetches, caches, and refreshes OIDC metadata automatically. |
| JWKS key management | Custom `IConfigurationRetriever` or manual key fetch | JWT Bearer handler's built-in `ConfigurationManager` | Handles key rotation, caching, and reactive refresh on validation failure. |
| Protected Resource Metadata endpoint | Custom middleware or controller for `/.well-known/oauth-protected-resource` | `AddMcp()` from MCP SDK | `McpAuthenticationHandler` auto-serves this endpoint based on `ResourceMetadata` configuration. |
| JWT parsing and validation | Manual JWT decode with `System.IdentityModel.Tokens.Jwt` | `AddJwtBearer()` middleware pipeline | Handles all validation (signature, issuer, audience, expiration, clock skew) as middleware. |
| Token expiration/clock skew | Custom DateTime checks | `TokenValidationParameters.ClockSkew` | Built into the JWT Bearer handler. |

**Key insight:** The entire auth pipeline (OIDC discovery, JWKS caching, JWT validation, Protected Resource Metadata serving) is handled by combining two existing libraries: `Microsoft.AspNetCore.Authentication.JwtBearer` and `ModelContextProtocol.AspNetCore`. The McpAuth library's job is configuration orchestration, not reimplementation.

## Common Pitfalls

### Pitfall 1: Keycloak Does Not Include `aud` in Access Tokens by Default
**What goes wrong:** Tokens issued by Keycloak lack the `aud` claim. Audience validation rejects every token.
**Why it happens:** Keycloak only adds `aud` to access tokens when an audience mapper is explicitly configured.
**How to avoid:** The provisioning script must create an `oidc-audience-mapper` on a client scope (e.g., `mcp:tools`) or directly on the realm default client scopes. Use `included.custom.audience` set to the server URL or `included.client.audience` pointing to the client.
**Warning signs:** All requests return 401 even with a fresh token from Keycloak. Decode the token and check for `aud` claim.

### Pitfall 2: Trusted Hosts Policy Blocks DCR
**What goes wrong:** Dynamic Client Registration returns 403 "Trusted Hosts policy rejected request."
**Why it happens:** Keycloak start-dev mode includes a "Trusted Hosts" policy on anonymous client registration by default.
**How to avoid:** The provisioning script deletes this policy via Admin API. Already documented in DCR spike.
**Warning signs:** HTTP 403 from the registration endpoint with `insufficient_scope` error.

### Pitfall 3: .NET Default ClockSkew of 5 Minutes
**What goes wrong:** Expired tokens are accepted for up to 5 minutes after expiration.
**Why it happens:** `TokenValidationParameters.ClockSkew` defaults to `TimeSpan.FromMinutes(5)` in Microsoft.IdentityModel.Tokens.
**How to avoid:** Explicitly set `ClockSkew = TimeSpan.FromMinutes(1)` (per D-11). Never rely on the default.
**Warning signs:** Expired tokens passing validation; check ClockSkew value in tests.

### Pitfall 4: Keycloak Issuer URL Trailing Slash
**What goes wrong:** Issuer validation fails with "IDX10205: Issuer validation failed."
**Why it happens:** Keycloak's `iss` claim uses `http://localhost:8080/realms/master` (no trailing slash), but the configured `ValidIssuer` might have a trailing slash.
**How to avoid:** Use the exact Keycloak realm URL without trailing slash as `ValidIssuer`. The `Authority` can have a trailing slash (JWT Bearer appends `/.well-known/openid-configuration`), but `ValidIssuer` must match the `iss` claim exactly.
**Warning signs:** Token validation failures mentioning issuer mismatch.

### Pitfall 5: Server Startup Blocked by Keycloak Being Down
**What goes wrong:** `WebApplication.Run()` hangs or crashes because the JWT Bearer handler tries to fetch OIDC metadata at startup.
**Why it happens:** The `ConfigurationManager` fetches metadata lazily on first authentication request, NOT at startup. However, if health checks or eager middleware access trigger a request, it can fail.
**How to avoid:** The JWT Bearer handler's `ConfigurationManager` is lazy -- metadata is fetched on first authentication attempt, not at `app.Run()`. This satisfies D-17 naturally. Just avoid any startup code that triggers authentication. If metadata fetch fails at runtime, the handler retries on subsequent requests using `RefreshInterval` (default 5 minutes for failure retries).
**Warning signs:** Startup hangs only if custom code triggers authentication during startup.

### Pitfall 6: ValidateAudience = true Without Custom Validator Is Not Strict Enough
**What goes wrong:** Tokens without `aud` claim are accepted.
**Why it happens:** The default .NET `AudienceValidator` behavior allows tokens through when the token has no `aud` and `ValidAudiences` is set but validation is lenient.
**How to avoid:** Always provide a custom `AudienceValidator` delegate that explicitly rejects tokens without any audience.
**Warning signs:** Tests with tokens lacking `aud` pass when they should fail.

### Pitfall 7: FrameworkReference vs NuGet for JwtBearer in Library Project
**What goes wrong:** McpAuth library cannot reference `Microsoft.AspNetCore.Authentication.JwtBearer` types.
**Why it happens:** `JwtBearer` is part of `Microsoft.AspNetCore.App` shared framework, not a standalone NuGet for apps targeting net9.0.
**How to avoid:** In `McpAuth.csproj`, add `<FrameworkReference Include="Microsoft.AspNetCore.App" />` under the net9.0 ItemGroup (alongside the existing `ModelContextProtocol.AspNetCore` reference). Do NOT add a NuGet PackageReference for JwtBearer in the library.
**Warning signs:** Build errors about missing `JwtBearerDefaults` or `JwtBearerOptions` types.

## Code Examples

### Example 1: Complete DiceServer Program.cs (Target End State for Phase 2)

```csharp
// Source: Based on official MCP C# auth tutorial
// (https://modelcontextprotocol.io/docs/tutorials/security/authorization)
// adapted for McpAuth library DI surface

using McpAuth.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMcpOAuth2(options =>
{
    options.AuthServerUrl = "http://localhost:8080/realms/master";
    options.Audience = "dice-server"; // client_id from DCR
    options.ServerUrl = "http://localhost:3000";
});

builder.Services.AddMcpServer()
    .WithHttpTransport();

var app = builder.Build();

app.MapMcpOAuth2Metadata();
app.MapMcp().RequireAuthorization();

app.Run("http://localhost:3000");
```

### Example 2: Keycloak Audience Mapper via Admin API

```bash
# Source: Keycloak source code (AudienceProtocolMapper.java) + REST API docs

# 1. Get admin token
ADMIN_TOKEN=$(curl -s -X POST http://localhost:8080/realms/master/protocol/openid-connect/token \
  -d "client_id=admin-cli&username=admin&password=admin&grant_type=password" | jq -r '.access_token')

# 2. Create mcp:tools client scope
SCOPE_ID=$(curl -s -X POST "http://localhost:8080/admin/realms/master/client-scopes" \
  -H "Authorization: Bearer $ADMIN_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "mcp:tools",
    "protocol": "openid-connect",
    "attributes": {
      "include.in.token.scope": "true",
      "display.on.consent.screen": "true"
    }
  }' -w "%{http_code}" -o /dev/null)

# 3. Get the scope ID
SCOPE_UUID=$(curl -s -H "Authorization: Bearer $ADMIN_TOKEN" \
  "http://localhost:8080/admin/realms/master/client-scopes" \
  | jq -r '.[] | select(.name=="mcp:tools") | .id')

# 4. Create audience mapper on the scope
curl -s -X POST \
  "http://localhost:8080/admin/realms/master/client-scopes/$SCOPE_UUID/protocol-mappers/models" \
  -H "Authorization: Bearer $ADMIN_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "name": "audience-mapper",
    "protocol": "openid-connect",
    "protocolMapper": "oidc-audience-mapper",
    "config": {
      "included.custom.audience": "dice-server",
      "access.token.claim": "true",
      "id.token.claim": "false",
      "introspection.token.claim": "true"
    }
  }'

# 5. Add scope as default scope for the realm
curl -s -X PUT \
  "http://localhost:8080/admin/realms/master/default-default-client-scopes/$SCOPE_UUID" \
  -H "Authorization: Bearer $ADMIN_TOKEN"
```

### Example 3: McpAuthOptions with FrameworkReference in csproj

```xml
<!-- McpAuth.csproj net9.0 ItemGroup (existing + new) -->
<ItemGroup Condition="'$(TargetFramework)' == 'net9.0'">
  <PackageReference Include="ModelContextProtocol.AspNetCore" Version="1.1.0" />
  <FrameworkReference Include="Microsoft.AspNetCore.App" />
</ItemGroup>
```

### Example 4: Keycloak Provisioning Script Structure

```bash
#!/bin/bash
# provision-keycloak.sh
# Run after Keycloak is healthy in docker-compose

KEYCLOAK_URL="${KEYCLOAK_URL:-http://localhost:8080}"
REALM="${REALM:-master}"
ADMIN_USER="${ADMIN_USER:-admin}"
ADMIN_PASS="${ADMIN_PASS:-admin}"

# Wait for Keycloak to be ready
echo "Waiting for Keycloak..."
until curl -sf "$KEYCLOAK_URL/realms/$REALM" > /dev/null 2>&1; do
  sleep 2
done
echo "Keycloak is ready."

# 1. Get admin token
ADMIN_TOKEN=$(curl -s -X POST "$KEYCLOAK_URL/realms/$REALM/protocol/openid-connect/token" \
  -d "client_id=admin-cli&username=$ADMIN_USER&password=$ADMIN_PASS&grant_type=password" \
  | jq -r '.access_token')

# 2. Delete Trusted Hosts policy (enables anonymous DCR)
POLICY_ID=$(curl -s -H "Authorization: Bearer $ADMIN_TOKEN" \
  "$KEYCLOAK_URL/admin/realms/$REALM/components?type=org.keycloak.services.clientregistration.policy.ClientRegistrationPolicy" \
  | jq -r '.[] | select(.name=="Trusted Hosts" and .subType=="anonymous") | .id')

if [ -n "$POLICY_ID" ] && [ "$POLICY_ID" != "null" ]; then
  curl -s -X DELETE -H "Authorization: Bearer $ADMIN_TOKEN" \
    "$KEYCLOAK_URL/admin/realms/$REALM/components/$POLICY_ID"
  echo "Deleted Trusted Hosts policy: $POLICY_ID"
fi

# 3. Create mcp:tools scope with audience mapper
# ... (see Example 2 above)

echo "Keycloak provisioning complete."
```

### Example 5: Docker Compose Keycloak Service

```yaml
# Added to /Aretaslab/infra/docker-compose.yml
  keycloak:
    image: quay.io/keycloak/keycloak:latest
    container_name: aretaslab-keycloak
    restart: unless-stopped
    command: start-dev
    environment:
      KC_BOOTSTRAP_ADMIN_USERNAME: admin
      KC_BOOTSTRAP_ADMIN_PASSWORD: admin
    ports:
      - "127.0.0.1:8080:8080"
    healthcheck:
      test: ["CMD-SHELL", "exec 3<>/dev/tcp/localhost/8080 && echo -e 'GET /realms/master HTTP/1.1\r\nHost: localhost\r\nConnection: close\r\n\r\n' >&3 && cat <&3 | head -1 | grep -q '200 OK'"]
      interval: 10s
      timeout: 5s
      retries: 12
      start_period: 30s
```

Note: Keycloak's start-dev mode does not include a dedicated healthcheck endpoint. The healthcheck uses a raw TCP connection to verify HTTP 200 on `/realms/master`. Alternative: `curl -sf http://localhost:8080/realms/master > /dev/null` (requires curl in the container -- Keycloak image is based on UBI and may include it).

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| MCP SDK preview packages | `ModelContextProtocol` 1.1.0 + `ModelContextProtocol.AspNetCore` 1.1.0 stable | 2025 (v1.0 release) | No need for `--prerelease` flag. Packages are stable. |
| Token introspection (TypeScript/Python pattern) | Local JWT validation (C# pattern) | Architecture decision | C# has first-class JWT support. No network call per request. |
| LogTo as auth server | Keycloak | Phase 1 DCR spike | LogTo does not support anonymous DCR (RFC 7591). |
| 5-minute default ClockSkew | 1-minute explicit ClockSkew | Project decision D-11 | Tighter security window for token expiration. |

**Deprecated/outdated:**
- REQUIREMENTS.md still references "LogTo" in DISC-02, DISC-03, DI-02 -- these should be read as "Keycloak" per D-01.
- ROADMAP.md references "LogTo" in Phase 2 success criteria -- same substitution applies.

## Open Questions

1. **ProtectedResourceMetadata `Resource` property -- what URL should it be?**
   - What we know: The official MCP C# sample uses the server URL (e.g., `http://localhost:3000/`). The MCP spec says `resource` should be the URI of the protected resource.
   - What's unclear: If `ServerUrl` is not configured in `McpAuthOptions`, should the library auto-detect it from the request? The official sample hardcodes it.
   - Recommendation: Require `ServerUrl` as a third parameter in `McpAuthOptions`, or make it optional and infer from request context. For Phase 2, make it optional -- if null, use a placeholder that the consumer must override.

2. **McpAuth.csproj multi-target: can DI extensions live in netstandard2.0?**
   - What we know: All DI and auth code depends on ASP.NET Core types (JwtBearerOptions, McpAuthenticationDefaults) which are net9.0-only.
   - What's unclear: Should the netstandard2.0 target contain anything useful for Phase 2?
   - Recommendation: All Phase 2 code goes in the net9.0 target. The netstandard2.0 target remains minimal (shared models/interfaces only if any).

3. **Does `McpAuthenticationHandler` auto-serve `/.well-known/oauth-protected-resource` or does it require explicit endpoint mapping?**
   - What we know: The `McpAuthenticationHandler` documentation says it "handles resource metadata endpoint requests." The `ResourceMetadataUri` defaults to `/.well-known/oauth-protected-resource/<resource-path>`. The official tutorial says the endpoint is automatically hosted.
   - What's unclear: Whether `UseAuthentication()` alone is sufficient or if additional middleware/endpoint registration is needed.
   - Recommendation: In implementation, test that calling `app.UseAuthentication()` with `AddMcp()` configured automatically serves the PRM endpoint. If not, use `app.MapGet("/.well-known/oauth-protected-resource", ...)` as fallback. HIGH confidence it is automatic.

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xUnit 2.9.2 |
| Config file | `tests/McpAuth.Tests/McpAuth.Tests.csproj` (implicit xunit config) |
| Quick run command | `dotnet test tests/McpAuth.Tests/ --filter "Category=Phase2" --no-build -v q` |
| Full suite command | `dotnet test tests/McpAuth.Tests/ --no-build -v q` |

### Phase Requirements to Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| DISC-01 | `/.well-known/oauth-protected-resource` returns valid JSON | integration | `dotnet test --filter "FullyQualifiedName~ProtectedResourceMetadataTests"` | No -- Wave 0 |
| DISC-02 | PRM JSON contains `authorization_servers` with Keycloak URL | integration | Same test class | No -- Wave 0 |
| DISC-03 | Library discovers OIDC metadata from Authority URL | integration | `dotnet test --filter "FullyQualifiedName~OidcDiscoveryTests"` | No -- Wave 0 |
| TOKEN-01 | Valid JWT from Keycloak passes validation | integration | `dotnet test --filter "FullyQualifiedName~JwtValidationTests"` | No -- Wave 0 |
| TOKEN-02 | iss, aud, exp, signature all verified | unit | `dotnet test --filter "FullyQualifiedName~TokenValidationParametersTests"` | No -- Wave 0 |
| TOKEN-03 | Token without aud claim is rejected | unit | Same test class | No -- Wave 0 |
| TOKEN-04 | ClockSkew is 1 minute, not 5 | unit | Same test class | No -- Wave 0 |
| TOKEN-05 | JWKS cache handles key rotation | integration | `dotnet test --filter "FullyQualifiedName~JwksCacheTests"` | No -- Wave 0 |
| DI-01 | `AddMcpOAuth2()` registers required services | unit | `dotnet test --filter "FullyQualifiedName~DiRegistrationTests"` | No -- Wave 0 |
| DI-02 | Missing AuthServerUrl or Audience throws at config time | unit | Same test class | No -- Wave 0 |
| DI-03 | `MapMcpOAuth2Metadata()` registers middleware pipeline | integration | `dotnet test --filter "FullyQualifiedName~MiddlewarePipelineTests"` | No -- Wave 0 |

### Sampling Rate
- **Per task commit:** `dotnet test tests/McpAuth.Tests/ --filter "Category=Phase2" --no-build -v q`
- **Per wave merge:** `dotnet test tests/McpAuth.Tests/ --no-build -v q`
- **Phase gate:** Full suite green before `/gsd:verify-work`

### Wave 0 Gaps
- [ ] `tests/McpAuth.Tests/DiRegistrationTests.cs` -- covers DI-01, DI-02
- [ ] `tests/McpAuth.Tests/TokenValidationParametersTests.cs` -- covers TOKEN-02, TOKEN-03, TOKEN-04
- [ ] `tests/McpAuth.Tests/ProtectedResourceMetadataTests.cs` -- covers DISC-01, DISC-02
- [ ] `tests/McpAuth.Tests/IntegrationTestBase.cs` -- shared `WebApplicationFactory` setup
- [ ] Add NuGet references: `Microsoft.AspNetCore.Mvc.Testing` to test project

## Sources

### Primary (HIGH confidence)
- [MCP Authorization Tutorial - C# tab](https://modelcontextprotocol.io/docs/tutorials/security/authorization) - Complete official C# code sample using Keycloak + JWT Bearer + AddMcp()
- [McpAuthenticationExtensions API](https://csharp.sdk.modelcontextprotocol.io/api/Microsoft.Extensions.DependencyInjection.McpAuthenticationExtensions.html) - AddMcp() method signatures
- [McpAuthenticationOptions API](https://csharp.sdk.modelcontextprotocol.io/api/ModelContextProtocol.AspNetCore.Authentication.McpAuthenticationOptions.html) - ResourceMetadata, ResourceMetadataUri properties
- [McpAuthenticationDefaults API](https://csharp.sdk.modelcontextprotocol.io/api/ModelContextProtocol.AspNetCore.Authentication.McpAuthenticationDefaults.html) - AuthenticationScheme = "McpAuth"
- [NuGet: ModelContextProtocol.AspNetCore 1.1.0](https://www.nuget.org/packages/ModelContextProtocol.AspNetCore/) - Latest stable version
- [Keycloak AudienceProtocolMapper source](https://github.com/keycloak/keycloak/blob/main/services/src/main/java/org/keycloak/protocol/oidc/mappers/AudienceProtocolMapper.java) - PROVIDER_ID = "oidc-audience-mapper", config keys
- [ASP.NET Core JWT Bearer PostConfigureOptions](https://github.com/dotnet/aspnetcore/blob/main/src/Security/Authentication/JwtBearer/src/JwtBearerPostConfigureOptions.cs) - Authority to MetadataAddress conversion, lazy ConfigurationManager
- DCR alternatives spike (`docs/spikes/dcr-alternatives-spike.md`) - Keycloak DCR evidence, Trusted Hosts policy

### Secondary (MEDIUM confidence)
- [Den Delimarsky: OAuth in MCP C# SDK](https://den.dev/blog/mcp-csharp-sdk-authorization/) - Pattern confirmation, AddMcp() usage
- [MCP Auth Demo with Keycloak (GitHub)](https://github.com/alefcarlos/mcpserver-auth-demo) - Real-world Keycloak + MCP C# example
- [Keycloak audience configuration](https://dev.to/metacosmos/how-to-configure-audience-in-keycloak-kp4) - Audience mapper setup via UI and API
- [Pulumi Keycloak AudienceProtocolMapper](https://www.pulumi.com/registry/packages/keycloak/api-docs/openid/audienceprotocolmapper/) - Config property names for audience mapper

### Tertiary (LOW confidence)
- [ASP.NET Core JWT Bearer with Keycloak unavailable at startup](https://github.com/aspnet/Security/issues/1848) - ConfigurationManager retry behavior (needs validation in actual implementation)

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH - Official MCP SDK + ASP.NET Core JWT Bearer are documented, stable, and confirmed by official tutorial
- Architecture: HIGH - Pattern directly from official MCP C# auth tutorial, adapted for library wrapper
- Pitfalls: HIGH - Keycloak audience mapper + Trusted Hosts issues confirmed by real HTTP evidence in DCR spike
- Keycloak Admin API (audience mapper JSON payload): MEDIUM - Config keys confirmed from source code, but exact REST endpoint path (`/client-scopes/{id}/protocol-mappers/models`) needs validation at implementation time
- Startup behavior with Keycloak down: MEDIUM - ConfigurationManager is lazy (confirmed from source), but edge cases around retry intervals need testing

**Research date:** 2026-03-21
**Valid until:** 2026-04-21 (stable domain, MCP SDK at v1.1.0)
