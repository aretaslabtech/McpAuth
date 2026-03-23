# Phase 4: Demo Server and End-to-End Validation - Context

**Gathered:** 2026-03-22
**Status:** Ready for planning

<domain>
## Phase Boundary

Implementar las dos tools de dados en DiceServer (`roll_d6` pública y `roll_xdy` protegida) y validar el flujo OAuth2 completo end-to-end con un cliente MCP real. La infraestructura de auth ya está completa — esta fase solo agrega las tools y la prueba de integración final.

</domain>

<decisions>
## Implementation Decisions

### Estructura de respuesta de roll_xdy

- **D-01:** La tool devuelve JSON estructurado con dos campos: `rolls` (array de enteros con cada resultado individual) y `total` (suma). Ejemplo: `{"rolls": [3, 1, 4], "total": 8}`.
- **D-02:** `roll_d6` devuelve un entero simple (1–6), no JSON estructurado.

### Scope requerido en roll_xdy

- **D-03:** La tool usa `[McpAuthorize(Scopes = ["dice:roll"])]` — requiere token válido **y** el scope `dice:roll`. No basta con cualquier token autenticado.

### Validación de inputs en roll_xdy

- **D-04:** `x` (cantidad de dados) e `y` (caras por dado) deben ser enteros positivos (> 0). Valores inválidos retornan error MCP estándar.
- **D-05:** Límites máximos a discreción de Claude (evitar abusos como x=1000000).

### Enfoque de validación E2E

- **D-06:** La validación E2E se hace con **Insomnia** o un **script curl** (no un cliente MCP SDK completo). El flujo a probar: obtener token de Keycloak → llamar `roll_xdy` con Bearer token → verificar resultado.
- **D-07:** El scope `dice:roll` debe estar configurado en el realm `mcp-dice` de Keycloak para que el flujo completo funcione.

### Claude's Discretion

- Límites máximos de `x` e `y`
- Clase donde se implementan las tools (nuevo archivo `DiceTools.cs` en DiceServer)
- Nombre exacto del scope en Keycloak (debe coincidir con `dice:roll`)
- Formato exacto del mensaje de error para inputs inválidos

</decisions>

<specifics>
## Specific Ideas

- Respuesta de `roll_xdy`: `{"rolls": [3, 1, 4], "total": 8}` — limpio, parseable por cualquier cliente MCP.
- El scope `dice:roll` debe añadirse en el realm `mcp-dice` de Keycloak antes de poder obtener tokens con ese scope.

</specifics>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Requisitos de esta fase
- `.planning/REQUIREMENTS.md` §DEMO-01 a DEMO-05 — tools requeridas, comportamiento, flujo E2E

### Roadmap y success criteria
- `.planning/ROADMAP.md` §Phase 4 — 4 success criteria de aceptación

### Código existente (infraestructura auth ya lista)
- `src/DiceServer/Program.cs` — configuración actual del servidor (no requiere cambios)
- `src/McpAuth/Authorization/McpAuthorizeAttribute.cs` — atributo disponible para `[McpAuthorize(Scopes = [...])]`
- `src/McpAuth/Authorization/IMcpAuthContext.cs` — interfaz disponible como parámetro de tool

### Auth server
- `CLAUDE.md` §Authorization Server (Keycloak) — endpoints del realm `mcp-dice`, cómo añadir scopes

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `McpAuthorizeAttribute` — ya implementado, acepta `Scopes = ["dice:roll"]`
- `IMcpAuthContext` — inyectable como parámetro de método en tools protegidas
- `McpAuthorizationFilter` — ya registrado en el pipeline MCP de DiceServer

### Established Patterns
- Las tools MCP se registran con `[McpServerTool]` (patrón del MCP SDK oficial)
- `Program.cs` usa `.AddMcpServer().WithHttpTransport().AddAuthorizationFilters().WithRequestFilters(...)`
- No se necesita tocar el pipeline ni el `Program.cs` — solo agregar la clase de tools

### Integration Points
- Nueva clase `DiceTools` en `src/DiceServer/` con los dos métodos de tool
- `roll_xdy` lleva `[McpAuthorize(Scopes = ["dice:roll"])]` + puede recibir `IMcpAuthContext` como parámetro
- El scope `dice:roll` debe existir en Keycloak realm `mcp-dice` para el flujo E2E

</code_context>

<deferred>
## Deferred Ideas

- Logging de quién lanzó los dados (usar `IMcpAuthContext.Subject`) — backlog v2
- Tool adicional `roll_xdy` que requiera scope `subscriber` para demostrar roles Stripe — backlog v2

</deferred>

---

*Phase: 04-demo-server-and-end-to-end-validation*
*Context gathered: 2026-03-22*
