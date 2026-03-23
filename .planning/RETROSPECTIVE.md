# Project Retrospective

*A living document updated after each milestone. Lessons feed forward into future planning.*

## Milestone: v1.0 — MVP

**Shipped:** 2026-03-23
**Phases:** 5 | **Plans:** 12 | **Timeline:** 3 días (2026-03-20 → 2026-03-23)

### What Was Built

- Solución .NET 9 con `McpAuth` (librería multi-target), `DiceServer` (ASP.NET Core), y `McpAuth.Tests` (xUnit)
- `AddMcpOAuth2()` + `MapMcpOAuth2Metadata()` — DI surface completa en una llamada; abstrae JWT Bearer, OIDC discovery, PRM endpoint (RFC 9728)
- `[McpAuthorize(Scope = "...")]` + `McpAuthorizationFilter` — autorización por tool granular sin `RequireAuthorization` global
- `DcrHostedService` — DCR automático al startup contra Keycloak con persistencia JSON del `client_id`
- `IMcpAuthContext` — bridge via `IHttpContextAccessor` para acceder claims desde el código de la tool
- Keycloak productivo en `auth.aretaslab.tech` via Cloudflare Tunnel (realm `mcp-dice`, DCR anónimo habilitado)
- Scripts idempotentes: `keycloak-setup-dice-scope.sh` + `e2e-validate.sh` (5/5 checks E2E pasando)
- 87+ tests (unitarios e integración), 41 archivos C#, ~2,808 LOC

### What Worked

- **Spike temprano salvó semanas**: descubrir en Phase 1 que LogTo no soporta DCR anónimo permitió elegir Keycloak antes de construir nada crítico
- **Phase insertada (01.1)**: la numeración decimal para fases urgentes funcionó perfectamente — Keycloak en producción antes de que Phase 2 lo necesitara
- **ICallToolFilter como punto de auth**: más limpio que middleware global; permite granularidad por tool sin tocar el pipeline HTTP
- **Tests TDD**: escribir tests en rojo primero clarificó interfaces antes de implementar; el ciclo rojo→verde fue muy fluido
- **Scripts idempotentes**: `keycloak-setup-dice-scope.sh` diseñado para re-ejecutarse sin efectos duplicados — fundamental para CI eventual

### What Was Inefficient

- **REQUIREMENTS.md no se actualizó durante Phase 4**: los checkboxes de DEMO-01 a DEMO-05 quedaron sin marcar aunque el trabajo estaba hecho. Requirió corrección manual al archivar el milestone.
- **ROADMAP.md progress table no refleja realidad**: la tabla de progreso mostraba "Planning complete" para fases completadas. El ROADMAP debería actualizarse al completar cada phase, no solo al archivar.
- **`IMcpAuthContext` DI gap cerrado en Phase 3-04**: el bridge via `IHttpContextAccessor` se descubrió tarde (requirió un plan extra). Podría haberse detectado durante Phase 3-01 si los tests de integración end-to-end hubieran corrido antes.

### Patterns Established

- **`ICallToolFilter` para auth**: patrón validado para interceptar tool dispatch en MCP C# SDK
- **`HttpContext.Items["McpAuthContext"]` bridge**: el filtro setea el contexto, el DI lo lee — limpio y sin acoplamiento
- **`DcrHostedService` + `DcrPersistence`**: patrón de startup + JSON persistence para credenciales efímeras (aplicable a otras librería)
- **Phase insertada con numeración decimal**: 01.1 entre 01 y 02 para trabajo urgente no planeado — funciona bien con GSD tools

### Key Lessons

1. **Hacer el spike de infraestructura crítica primero, antes de construir**: el DCR spike evitó construir sobre LogTo. Aplicar a cualquier dependencia externa con comportamiento incierto.
2. **Los checkboxes de REQUIREMENTS.md deben actualizarse al completar cada plan**, no al final del milestone. Agregarlos al proceso de summary de cada phase.
3. **Probar E2E desde Phase 2 en adelante**: el gap `IMcpAuthContext` se hubiera detectado antes con un test de integración que llegara hasta la tool.
4. **Keycloak en producción desde el principio**: tener el auth server real disponible durante el desarrollo eliminó la necesidad de mocks complejos.

### Cost Observations

- Model mix: 100% opus (perfil quality)
- Timeline: 3 días calendario
- Notable: el contexto GSD mantuvo coherencia entre sesiones sin necesitar re-explicar el estado del proyecto

---

## Cross-Milestone Trends

### Process Evolution

| Milestone | Fases | Planes | Key Change |
|-----------|-------|--------|------------|
| v1.0 | 5 | 12 | Primera iteración — baseline establecido |

### Cumulative Quality

| Milestone | Tests | LOC (C#) | Scripts |
|-----------|-------|----------|---------|
| v1.0 | 87+ | ~2,808 | 2 |

### Top Lessons (Verified Across Milestones)

1. Spike temprano de dependencias externas críticas evita reescrituras costosas
2. Mantener documentos de requisitos actualizados en tiempo real, no al archivar
