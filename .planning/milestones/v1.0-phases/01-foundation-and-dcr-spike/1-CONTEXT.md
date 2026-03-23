# Phase 1: Foundation and DCR Spike - Context

**Gathered:** 2026-03-20
**Status:** Ready for planning

<domain>
## Phase Boundary

Compilar una solución .NET 9 con dos proyectos (librería + demo) wired al MCP SDK oficial, más un proyecto de tests scaffoldeado. La fase entrega también un spike documentado que responde: "¿LogTo soporta DCR anónimo (RFC 7591)?", con evidencia de peticiones reales.

No se implementa lógica de auth en esta fase — eso es Phase 2+. El único output de auth es la respuesta al spike.

</domain>

<decisions>
## Implementation Decisions

### Estructura de proyectos
- **D-01:** La solución tiene 3 proyectos: `McpAuth` (librería, netstandard2.0+net9.0), `DiceServer` (demo ASP.NET Core 9), `McpAuth.Tests` (xUnit, net9.0)
- **D-02:** Se descarta el split 4-proyectos (Core/AspNetCore/Demo/Tests) — dos proyectos de librería es over-engineering para v1
- **D-03:** El archivo de solución `.sln` va en la raíz del repositorio

### DCR spike
- **D-04:** El spike es un documento `.md` (no un script ni código): `docs/spikes/dcr-logto-spike.md`
- **D-05:** El documento incluye los comandos cURL exactos y las respuestas reales obtenidas de `https://auth.aretaslab.tech/oidc/reg`
- **D-06:** La evidencia mínima es: petición POST al endpoint DCR con body mínimo RFC 7591, y la respuesta completa (éxito o error). Si hay error, documentar qué requiere LogTo.
- **D-07:** El documento concluye con una decisión explícita: "Soporta DCR anónimo: SÍ/NO" y la estrategia para Phase 3

### LogTo endpoints (corrige CLAUDE.md)
- **D-08:** El endpoint base de OIDC es `https://auth.aretaslab.tech` (no `http://localhost:3001`)
- **D-09:** Discovery: `https://auth.aretaslab.tech/oidc/.well-known/openid-configuration`
- **D-10:** DCR: `https://auth.aretaslab.tech/oidc/reg`
- **D-11:** JWKS: `https://auth.aretaslab.tech/oidc/jwks`
- **D-12:** LogTo está detrás de reverse proxy (TRUST_PROXY_HEADER=1) — irrelevante para el cliente, pero relevant si se alojan endpoints en el mismo stack

### Claude's Discretion
- Naming de namespaces dentro de `McpAuth` y `DiceServer`
- Versión exacta del prerelease de `ModelContextProtocol` a usar (la más reciente disponible)
- Contenido del `Program.cs` placeholder en DiceServer (basta con que compile y arranque)
- Estructura interna de `docs/spikes/`

</decisions>

<specifics>
## Specific Ideas

- El spike de DCR es el entregable más importante de la fase — una respuesta incorrecta aquí bloquea Phase 3
- El endpoint `https://auth.aretaslab.tech/oidc/reg` ya existe en LogTo (aparece en la tabla de endpoints), lo que sugiere DCR podría estar habilitado — el spike lo confirma
- `McpAuth.Tests` queda vacío en esta fase, pero el proyecto debe compilar (sin tests = xUnit runner vacío)

</specifics>

<canonical_refs>
## Canonical References

**Downstream agents MUST read these before planning or implementing.**

### Requisitos cubiertos en esta fase
- `.planning/REQUIREMENTS.md` §INFRA-01, INFRA-02, INFRA-03 — estructura de proyectos, .NET 9, paquetes NuGet
- `.planning/REQUIREMENTS.md` §DCR-01 — qué debe responder el spike y qué evidencia se requiere

### Roadmap y success criteria
- `.planning/ROADMAP.md` §Phase 1 — success criteria exactos (4 criterios de aceptación)

### Corrección de configuración
- `CLAUDE.md` §LogTo — los endpoints correctos son `https://auth.aretaslab.tech` (ver decisiones D-08 a D-12)

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- Ninguno — el repositorio está en blanco. Phase 1 crea el scaffold desde cero.

### Established Patterns
- Ninguno aún — se establecen en esta fase

### Integration Points
- El `Program.cs` de `DiceServer` no necesita conectarse a nada en Phase 1 — basta con que el servidor arranque
- `McpAuth` debe referenciar `ModelContextProtocol` y `ModelContextProtocol.AspNetCore` (prerelease flag requerido)

</code_context>

<deferred>
## Deferred Ideas

- Ninguna — la discusión se mantuvo dentro del scope de Phase 1

</deferred>

---

*Phase: 01-foundation-and-dcr-spike*
*Context gathered: 2026-03-20*
