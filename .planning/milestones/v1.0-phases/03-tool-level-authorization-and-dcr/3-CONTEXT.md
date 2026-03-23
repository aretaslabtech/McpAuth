# Phase 3: Tool-Level Authorization and DCR Implementation - Context

**Gathered:** 2026-03-22
**Status:** Ready for planning

<domain>
## Phase Boundary

La librería permite marcar tools MCP individuales con `[McpAuthorize]` para exigir token válido y/o scopes específicos. Tools sin el atributo son públicas por defecto. Dentro de una tool protegida, el código puede acceder a los claims del caller via `IMcpAuthContext`. Además, si `Audience` no está configurado en `McpAuthOptions`, la librería ejecuta DCR automático al arrancar y persiste el `client_id` resultante.

No se implementan tools de dados ni flujo end-to-end — eso es Phase 4.

</domain>

<decisions>
## Implementation Decisions

### Mecánica del atributo [McpAuthorize]

- **D-01:** El enforcement ocurre **dentro del MCP SDK** (tool filter/interceptor), no en middleware HTTP. El error puede formarse como error MCP bien definido.
- **D-02:** El atributo acepta múltiples scopes: `[McpAuthorize(Scopes = ["dice:roll", "subscriber"])]`. Un solo scope también es válido como shorthand.
- **D-03:** El comportamiento por defecto sin atributo es **público** — una tool sin `[McpAuthorize]` es accesible sin token.
- **D-04:** Cuando el token es válido pero le falta el scope requerido, se rechaza con error **y** se loguea qué scope faltó para facilitar el debug.

### Superficie de IMcpAuthContext

- **D-05:** `IMcpAuthContext` expone: `Subject` (claim `sub`), `Scopes` (lista), `Email` (claim `email`), `PreferredUsername` (claim `preferred_username`), `RealmRoles` (roles de realm de Keycloak), y `Claims` (colección raw completa).
- **D-06:** El código de la tool accede a `IMcpAuthContext` como **parámetro de método** inyectado por el SDK en la firma del método de la tool.
- **D-07:** Si una tool **pública** recibe una llamada con token válido, `IMcpAuthContext` está disponible e **hidratado** con los claims del token. Si no hay token, es `null` (o un contexto vacío).
- **D-08:** `IMcpAuthContext` expone el método helper `HasScope(string scope)` para checks adicionales en runtime dentro del código de la tool.

### Persistencia del client_id DCR

- **D-09:** El `client_id` registrado via DCR se persiste en un **archivo JSON local** (`mcp-auth-client.json`) junto al binario del servidor. Nombre de archivo a discreción de Claude.
- **D-10:** Si el archivo no existe al arrancar (primer arranque o borrado), la librería ejecuta DCR automático y guarda el resultado. Si el DCR falla, el startup **se bloquea** con excepción.
- **D-11:** Si `Audience` está configurado manualmente en `McpAuthOptions`, tiene prioridad — el `client_id` del archivo persistido no lo sobreescribe.
- **D-12:** DCR se activa **automáticamente** si `Audience` no está configurado. No requiere llamada explícita del desarrollador. Si `Audience` está configurado, DCR se omite.

### Formato del error de autorización

- **D-13:** El error sigue el **formato estándar MCP** — JSON-RPC con `{"error": {"code": -32001, "message": "..."}}` (o el código MCP que corresponda a Unauthorized).
- **D-14:** La respuesta HTTP incluye el header `WWW-Authenticate: Bearer resource_metadata="..."` según RFC 9728 — lo que indica la especificación MCP.
- **D-15:** Los mensajes de error **distinguen** entre tres casos: "sin token", "token inválido/expirado", "scope insuficiente". No se usa un mensaje genérico.
- **D-16:** Los errores de auth se loguean **solo cuando hay flag de debug activo** — no a nivel Warning en producción.

### Claude's Discretion

- Nombre del archivo JSON de persistencia DCR
- Código numérico exacto del error JSON-RPC para auth (dentro del rango estándar MCP)
- Cómo se implementa la inyección de `IMcpAuthContext` como parámetro de método (via IToolFilter o equivalente del SDK)
- Representación interna de `IMcpAuthContext` cuando no hay token en tools públicas (null vs objeto vacío)
- Namespace de `[McpAuthorize]` e `IMcpAuthContext` dentro de `McpAuth`

</decisions>

<specifics>
## Specific Ideas

- DCR ya funciona en el realm `mcp-dice` (Phase 01.1 lo validó): Trusted Hosts eliminada, registro anónimo habilitado en `https://auth.aretaslab.tech/realms/mcp-dice/clients-registrations/openid-connect`.
- El `Program.cs` actual tiene `app.MapMcp().RequireAuthorization()` que protege todo el servidor globalmente. Phase 3 debe cambiar esto para que la autorización sea opt-in por tool via `[McpAuthorize]`.
- `RealmRoles` de Keycloak vienen en el claim `realm_access.roles` del JWT — el parser de `IMcpAuthContext` debe extraerlo explícitamente.

</specifics>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Requisitos cubiertos en esta fase
- `.planning/REQUIREMENTS.md` §AUTH-01 a AUTH-06 — atributo `[McpAuthorize]`, scope enforcement, tool pública/protegida, error 401, `IMcpAuthContext`
- `.planning/REQUIREMENTS.md` §DCR-02, DCR-03, DCR-04 — DCR automático, persistencia de client_id, estrategia alternativa si falla

### Roadmap y success criteria
- `.planning/ROADMAP.md` §Phase 3 — 5 success criteria de aceptación

### Código existente (Phase 2)
- `src/McpAuth/McpAuthOptions.cs` — opciones actuales, `Audience` es el campo que determina si DCR se activa
- `src/McpAuth/DependencyInjection/McpOAuth2ServiceCollectionExtensions.cs` — DI actual, punto de extensión para DCR automático
- `src/McpAuth/IMcpOAuth2Builder.cs` — builder fluent, puede necesitar extensión para DCR
- `src/DiceServer/Program.cs` — `MapMcp().RequireAuthorization()` debe cambiar a autorización por tool

### Auth server y DCR
- `docs/spikes/dcr-alternatives-spike.md` — evidencia de DCR en Keycloak, endpoint de registro, estructura de respuesta
- `CLAUDE.md` §Authorization Server (Keycloak) — endpoints del realm `mcp-dice`, setup post-arranque

### Spec MCP
- `CLAUDE.md` §Technology Stack — `ModelContextProtocol.AspNetCore.Authentication`, `McpAuthenticationDefaults.AuthenticationScheme`

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `McpAuthOptions.Audience` — el campo nulo/vacío es el trigger para activar DCR automático (D-12)
- `McpOAuth2ServiceCollectionExtensions.AddMcpOAuth2()` — punto donde se registra la lógica de DCR si `Audience` no está configurado
- `IMcpOAuth2Builder` / `McpOAuth2Builder` — builder fluent disponible para encadenar configuración DCR si se necesita
- `JwtBearerEvents.OnTokenValidated` — patrón ya establecido para hooks post-validación; `IMcpAuthContext` puede hidratarse aquí

### Established Patterns
- Toda lógica ASP.NET Core va dentro de `#if NET9_0_OR_GREATER` (patrón del multi-target de `McpAuth.csproj`)
- Opciones se validan en `McpAuthOptions.Validate()` — la lógica de "Audience obligatorio si no hay DCR" encaja aquí
- Logger se obtiene via `ILoggerFactory` desde `HttpContext.RequestServices` (ver patrón en `McpOAuth2ServiceCollectionExtensions`)

### Integration Points
- El tool filter/interceptor del MCP SDK es donde `[McpAuthorize]` ejecuta el check — investigar la API de `IToolFilter` o equivalente en `ModelContextProtocol.AspNetCore`
- `IMcpAuthContext` necesita registrarse en DI con lifetime `Scoped` para que esté disponible por request
- `app.MapMcp()` en `DiceServer/Program.cs` debe perder el `.RequireAuthorization()` global — la autorización pasa a ser responsabilidad del atributo

</code_context>

<deferred>
## Deferred Ideas

- Lógica de suscripción activa (`[McpAuthorize(Scope = "subscriber")]`) — se puede usar con lo implementado en Phase 3, pero la integración con Stripe/Keycloak roles es backlog v2
- Multi-tenant / múltiples authorization servers — backlog v2 (ADV-01)
- Health check de conectividad con Keycloak — backlog v2 (ADV-04)

</deferred>

---

*Phase: 03-tool-level-authorization-and-dcr*
*Context gathered: 2026-03-22*
