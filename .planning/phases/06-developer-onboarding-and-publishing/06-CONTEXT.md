# Phase 06: Developer Onboarding and Publishing - Context

**Gathered:** 2026-03-23
**Status:** Ready for planning

<domain>
## Phase Boundary

Un desarrollador nuevo puede descubrir la librería, entender cómo usarla, configurar Keycloak desde cero, e instalar el package en su proyecto.

Entregables:
- `README.md` — quickstart end-to-end completo
- `docs/usage.md` — guía completa con opciones avanzadas, arquitectura, verificación y troubleshooting
- `scripts/keycloak-create-realm.sh` — script idempotente que crea realm, elimina Trusted Hosts, crea scopes y mappers
- `scripts/publish-nuget.sh` — empaqueta, verifica y publica al feed de GitHub Packages

</domain>

<decisions>
## Implementation Decisions

### README: audiencia y estructura
- **D-01:** Lector objetivo: desarrollador .NET que conoce MCP y quiere añadir auth. No se explica qué es MCP.
- **D-02:** El quickstart es end-to-end: incluye configurar Keycloak con el script, instalar el package, configurar el servidor, y decorar tools — no asume Keycloak previo.
- **D-03:** Documento completo (no una página mínima con links). Cubre todo lo necesario para ir de cero a servidor MCP protegido funcional.
- **D-04:** Texto limpio — sin badges, sin diagramas. Solo prosa y bloques de código.

### docs/usage.md: estructura y profundidad
- **D-05:** Cubre lo que el README no cubre: opciones avanzadas de `McpAuthOptions` (`ClockSkew`, `JwksCacheInterval`, `RequireHttpsMetadata`, `ScopesSupported`), verificación E2E con curl/Insomnia, y troubleshooting.
- **D-06:** Incluye sección de arquitectura interna: cómo funciona DCR (`DcrHostedService` registra el cliente al arrancar), cómo funciona el filtro de autorización (`McpAuthorizationFilter` + `[McpAuthorize]`), y el flujo JWT Bearer end-to-end.
- **D-07:** Incluye sección "Verificación" con comandos concretos: curl al endpoint `/.well-known/oauth-protected-resource`, curl al tool público (sin token), curl al tool protegido (sin token → 401, con token válido → 200).
- **D-08:** Incluye sección de troubleshooting con errores comunes (ver Área de discreción para lista exacta — Claude debe identificarlos del código y del historial del proyecto).

### keycloak-create-realm.sh: alcance e idempotencia
- **D-09:** El script crea la infraestructura completa del realm: crear realm, eliminar política Trusted Hosts (DCR anónimo), crear client scope con el nombre parametrizado, crear audience mapper, y añadir el scope como default.
- **D-10:** Parámetros obligatorios vía variables de entorno: `KC_REALM` (nombre del realm), `KC_AUDIENCE` (valor del audience claim, ej. `dice-server`), `KC_SCOPE` (nombre del scope, ej. `dice:roll`). `KC_URL`, `KC_ADMIN_USER`, `KC_ADMIN_PASSWORD` también parametrizables con defaults.
- **D-11:** Idempotencia: re-verifica cada recurso y corrige si algo cambió. No "skip si existe" — verifica el estado y aplica los cambios necesarios para llegar al estado deseado.
- **D-12:** Al terminar, el script imprime los endpoints activos: discovery URL, authorization endpoint, token endpoint, DCR endpoint, Admin API URL. Permite al desarrollador copiar los valores directamente en su configuración.
- **D-13:** El script absorbe la lógica de `keycloak-setup-dice-scope.sh` — ese script existente ya implementa el patrón idempotente para scope y mapper. El nuevo script reutiliza el mismo patrón y añade la creación de realm y eliminación de Trusted Hosts.

### publish-nuget.sh: flujo de publicación
- **D-14:** Credenciales via archivo `.env` en la raíz del repo (no versionado): `GITHUB_TOKEN`, `GITHUB_OWNER`. El script hace `source .env` al arrancar.
- **D-15:** El script ejecuta en orden: bump de versión en `McpAuth.csproj` → `dotnet build` → `dotnet test` → `dotnet pack` → `dotnet nuget push`. Si cualquier paso falla, se detiene.
- **D-16:** Bump de versión automático: el script incrementa el patch version en `McpAuth.csproj` antes de empaquetar (lee `<Version>`, incrementa el tercer segmento, escribe de vuelta). No acepta versión como argumento.
- **D-17:** `docs/usage.md` explica cómo el instalador añade el feed: `dotnet nuget add source https://nuget.pkg.github.com/OWNER/index.json --name github --username USER --password TOKEN`.

### Claude's Discretion
- Errores concretos a incluir en troubleshooting (identificar desde el código y spikes)
- Formato exacto del `.env.example` que se versiona como referencia
- Si el script de publicación crea un commit git con la nueva versión o solo modifica el csproj
- Orden exacto de secciones dentro de README y docs/usage.md

</decisions>

<specifics>
## Specific Ideas

- El quickstart del README debe poder seguirse sin leer docs/usage.md — todo lo necesario para el caso normal está ahí
- El script keycloak-create-realm.sh es el artefacto que permite a un nuevo equipo reproducir la configuración del DiceServer en su propio Keycloak en una sola ejecución
- El output final del script de Keycloak debe ser un bloque listo para copiar en `appsettings.json` o en variables de entorno

</specifics>

<canonical_refs>
## Canonical References

**Los agentes downstream DEBEN leer estos archivos antes de planificar o implementar.**

### Requisitos de la fase
- `.planning/REQUIREMENTS.md` — DOC-02, DOC-03, KC-01, KC-02, PKG-03, PKG-04

### API surface de la librería (para documentar)
- `src/McpAuth/McpAuthOptions.cs` — todas las opciones configurables con sus tipos y defaults
- `src/DiceServer/Program.cs` — ejemplo de integración completo (AddMcpOAuth2, AddAuthorizationFilters, MapMcpOAuth2Metadata)
- `src/McpAuth/DependencyInjection/McpOAuth2ServiceCollectionExtensions.cs` — extension methods públicos
- `src/McpAuth/DependencyInjection/McpOAuth2EndpointRouteBuilderExtensions.cs` — MapMcpOAuth2Metadata
- `src/McpAuth/Authorization/McpAuthorizeAttribute.cs` — atributo de autorización

### Scripts existentes (para reutilizar patrones)
- `scripts/keycloak-setup-dice-scope.sh` — patrón idempotente para scope y audience mapper (D-13: reutilizar este patrón en el nuevo script)
- `scripts/e2e-validate.sh` — comandos curl de referencia para la sección de verificación

### Contexto de fases anteriores
- `.planning/phases/05-api-documentation-and-package-build/05-CONTEXT.md` — decisiones de packaging (PackageId, Version, feed GitHub Packages)

### Infraestructura Keycloak (para los scripts y la documentación)
- `CLAUDE.md` §Constraints — endpoints de Keycloak, setup obligatorio Trusted Hosts, comandos Admin API
- `/home/ubuntu/.claude/projects/-Aretaslab-desarrollos/memory/project_keycloak_infra.md` — Keycloak productivo en auth.aretaslab.tech

</canonical_refs>

<code_context>
## Existing Code Insights

### Reusable Assets
- `scripts/keycloak-setup-dice-scope.sh`: implementa exactamente el patrón de idempotencia necesario (check → create/update). El nuevo script extiende este patrón con la creación de realm y eliminación de Trusted Hosts.
- `scripts/e2e-validate.sh`: contiene comandos curl que pueden adaptarse directamente para la sección "Verificación" de docs/usage.md.

### Established Patterns
- Keycloak Admin API: `select(.name=="X") | .id` para check idempotente, `DELETE /components/$ID` para Trusted Hosts — ya documentado en CLAUDE.md.
- `McpAuthOptions`: 7 propiedades públicas con XML docs completos — la sección de opciones avanzadas en usage.md puede basarse directamente en esos comentarios.

### Integration Points
- README referencia el DiceServer como ejemplo canónico de implementación
- El script de publicación modifica `src/McpAuth/McpAuth.csproj` (version bump) — requiere que el csproj esté limpio

</code_context>

<deferred>
## Deferred Ideas

- GitHub Actions para publicación automática al hacer push de un tag — v2 backlog (ya en REQUIREMENTS.md)
- `<PackageReadmeFile>README.md</PackageReadmeFile>` en el csproj — puede añadirse opcionalmente si el planner lo considera trivial
- Publicación en nuget.org público — fuera de scope v1.1

</deferred>

---

*Phase: 06-developer-onboarding-and-publishing*
*Context gathered: 2026-03-23*
