# Phase 2: Discovery, Token Validation, and DI - Context

**Gathered:** 2026-03-20
**Status:** Ready for planning

<domain>
## Phase Boundary

La librería valida tokens JWT de Keycloak, expone el endpoint de metadatos OAuth2 (`/.well-known/oauth-protected-resource`), descubre automáticamente los metadatos del Authorization Server, y provee una superficie de DI limpia con una sola llamada `AddMcpOAuth2()`.

No se implementa autorización por tool ni DCR completo en esta fase — eso es Phase 3. El developer configura `Audience` manualmente con el `client_id` que tenga; en Phase 3 se inyecta automáticamente desde persistencia DCR.

</domain>

<decisions>
## Implementation Decisions

### Auth server

- **D-01:** Keycloak es el auth server. Casdoor descartado.
- **D-02:** Docker de Keycloak se añade al `docker-compose.yml` existente en `/Aretaslab/infra/`. No es un compose separado.
- **D-03:** El setup incluye un script de provisioning que elimina la política "Trusted Hosts" y configura el audience mapper en el realm `master`.

### DI surface

- **D-04:** `AddMcpOAuth2(options => ...)` devuelve un builder fluent (`IMcpOAuth2Builder`) para encadenar extensiones futuras.
- **D-05:** La configuración mínima obligatoria son dos campos: `AuthServerUrl` (URL base de Keycloak, ej. `http://localhost:8080/realms/master`) y `Audience` (el `client_id` registrado por DCR).
- **D-06:** `app.MapMcpOAuth2Metadata()` se llama sobre `WebApplication` — no sobre un grupo de rutas.
- **D-07:** La clase de opciones se llama `McpAuthOptions`.

### Validación de tokens

- **D-08:** Validación JWT local (sin token introspection). Se usa el handler nativo de ASP.NET Core JWT Bearer.
- **D-09:** El claim `aud` se valida contra el `client_id` del registro DCR (un solo string). Token sin `aud` → rechazado.
- **D-10:** Keycloak no incluye `aud` en tokens de acceso por defecto — el audience mapper se configura en el provisioning del realm.
- **D-11:** ClockSkew default: `TimeSpan.FromMinutes(1)`. Configurable en `McpAuthOptions`.
- **D-12:** ClockSkew aplica a `exp` y `nbf` (comportamiento estándar del JWT Bearer handler de .NET).
- **D-13:** Si un token está expirado pero dentro del margen ClockSkew, se acepta **y** se loguea un warning mediante `ILogger`.

### JWKS caching

- **D-14:** Caché reactivo: las claves JWKS se recargan solo cuando una validación falla por "clave no encontrada". No hay timer proactivo en background.
- **D-15:** El intervalo de caché es configurable en `McpAuthOptions` (nombre de propiedad a decidir por Claude).
- **D-16:** Se delega al handler nativo JWT Bearer (`AutomaticRefreshInterval` de `JwtBearerOptions`) — sin `IConfigurationRetriever` propio.

### Arranque con Keycloak caído

- **D-17:** El servidor arranca aunque Keycloak esté inaccesible al inicio. La validación falla en runtime hasta que Keycloak esté disponible, pero no bloquea el startup.

### Suscripciones y roles

- **D-18 (contexto Phase 3):** Si el usuario tiene un token válido y no expirado con suscripción activa, no necesita re-autenticarse. La validación JWT local ya garantiza esto. La lógica de "suscripción activa = scope/rol específico" va en `[McpAuthorize(Scope = "subscriber")]` — Phase 3.

### Claude's Discretion

- Nombre de la propiedad del intervalo de caché JWKS en `McpAuthOptions`
- Namespace interno de `McpAuth` para los tipos de DI (`McpAuth.Extensions`, `McpAuth.Configuration`, etc.)
- Mensaje exacto del warning de ClockSkew
- Estructura interna del builder fluent (`IMcpOAuth2Builder`)
- Nombre del script de provisioning de Keycloak

</decisions>

<specifics>
## Specific Ideas

- "No queremos miles de clientes" — el `client_id` del DCR se persiste para que el mismo cliente se reutilice en cada arranque. En Phase 2 el developer lo configura manualmente en `McpAuthOptions.Audience`; en Phase 3 se carga automáticamente desde persistencia.
- El audience mapper de Keycloak debe incluirse en el script de provisioning del docker-compose — sin él, los tokens no llevan `aud` y toda validación falla.
- El servidor debe arrancar en desarrollo aunque Keycloak no esté levantado todavía (D-17) — el flujo de `docker-compose up` no garantiza orden de arranque.

</specifics>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Requisitos cubiertos en esta fase
- `.planning/REQUIREMENTS.md` §DISC-01, DISC-02, DISC-03 — endpoints de metadatos OAuth2, discovery automático del Authorization Server
- `.planning/REQUIREMENTS.md` §TOKEN-01 a TOKEN-05 — validación JWT local, claims obligatorios, audience explícito, ClockSkew, rotación JWKS
- `.planning/REQUIREMENTS.md` §DI-01, DI-02, DI-03 — superficie `AddMcpOAuth2()`, config mínima, `MapMcpOAuth2Metadata()`

### Roadmap y success criteria
- `.planning/ROADMAP.md` §Phase 2 — 5 success criteria de aceptación (nota: los criterios mencionan "LogTo" pero el auth server real es Keycloak)

### Stack y tecnología
- `CLAUDE.md` §Technology Stack — JWT Bearer nativo, paquetes MCP SDK (ModelContextProtocol.AspNetCore 1.1.0), decisión de NO usar token introspection

### Auth server y DCR
- `docs/spikes/dcr-alternatives-spike.md` — evidencia de DCR en Keycloak: Trusted Hosts policy bloquea por defecto, script de eliminación vía Admin API, audience mapper no incluido out-of-the-box
- `CLAUDE.md` §Authorization Server (Keycloak) — endpoints del realm `master`, setup obligatorio post-arranque, docker command

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `src/McpAuth/McpAuth.csproj` — librería multi-target (netstandard2.0;net9.0). `ModelContextProtocol.AspNetCore` solo disponible en net9.0. La lógica de DI y JWT Bearer vive en el target net9.0.
- `src/DiceServer/Program.cs` — placeholder mínimo. Phase 2 lo reemplaza con el wiring real de `AddMcpOAuth2()` y `MapMcpOAuth2Metadata()`.
- `tests/McpAuth.Tests/` — proyecto xUnit vacío listo para recibir tests de validación de tokens.

### Established Patterns
- La separación `netstandard2.0` vs `net9.0` en McpAuth.csproj (condition en ItemGroup) es el patrón para cualquier referencia a ASP.NET Core — solo en el target net9.0.

### Integration Points
- `AddMcpOAuth2()` se registra en `IServiceCollection` de ASP.NET Core — se llama en `builder.Services` antes de `builder.Build()`.
- `MapMcpOAuth2Metadata()` se llama sobre `WebApplication` después de `builder.Build()`.
- El handler JWT Bearer se registra como `DefaultChallengeScheme` usando `McpAuthenticationDefaults.AuthenticationScheme` del paquete `ModelContextProtocol.AspNetCore.Authentication`.

</code_context>

<deferred>
## Deferred Ideas

- Lógica de "suscripción activa" (rol/scope `subscriber`) — Phase 3 con `[McpAuthorize(Scope = "...")]`
- Persistencia automática del `client_id` DCR y carga automática en `McpAuthOptions.Audience` — Phase 3
- Múltiples authorization servers (multi-tenant) — v2 backlog (ADV-01)
- Health check endpoint para verificar conectividad con Keycloak — v2 backlog (ADV-04)

</deferred>

---

*Phase: 02-discovery-token-validation-di*
*Context gathered: 2026-03-20*
