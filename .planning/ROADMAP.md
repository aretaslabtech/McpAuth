# Roadmap: MCP OAuth2 Library para C#

## Milestones

- ✅ **v1.0 MVP** -- Phases 1-4 (shipped 2026-03-23)
- 🚧 **v1.1 Developer Experience** -- Phases 5-6 (in progress)

## Phases

<details>
<summary>✅ v1.0 MVP (Phases 1-4) -- SHIPPED 2026-03-23</summary>

- [x] Phase 01: Foundation and DCR Spike (2/2 plans) -- Scaffolding .NET 9 + spike DCR confirmo LogTo incompatible; Keycloak elegido
- [x] Phase 01.1: Keycloak + Cloudflare Tunnel (INSERTED) (2/2 plans) -- Keycloak productivo en auth.aretaslab.tech -- completed 2026-03-21
- [x] Phase 02: Discovery, Token Validation, and DI (2/2 plans) -- `AddMcpOAuth2()` + JWT Bearer + endpoint PRM (RFC 9728)
- [x] Phase 03: Tool-Level Authorization and DCR (4/4 plans) -- `[McpAuthorize]`, `IMcpAuthContext`, `DcrHostedService`
- [x] Phase 04: Demo Server and End-to-End Validation (2/2 plans) -- DiceTools E2E 5/5 -- completed 2026-03-23

Full archive: `.planning/milestones/v1.0-ROADMAP.md`

</details>

### 🚧 v1.1 Developer Experience (In Progress)

**Milestone Goal:** Hacer la libreria consumible por otros desarrolladores -- package publicado, API documentada, y guia completa para configurar Keycloak y arrancar un servidor MCP protegido.

- [x] **Phase 05: API Documentation and Package Build** - XML docs en toda la API publica + NuGet package metadata + dotnet pack funcional (completed 2026-03-23)
- [x] **Phase 06: Developer Onboarding and Publishing** - README quickstart, guia de uso, scripts Keycloak, script de publicacion, package instalable (completed 2026-03-23)

## Phase Details

### Phase 05: API Documentation and Package Build
**Goal**: La libreria McpAuth tiene documentacion IntelliSense completa y genera un .nupkg valido con metadata correcto
**Depends on**: Phase 04 (v1.0 complete)
**Requirements**: DOC-01, PKG-01, PKG-02
**Success Criteria** (what must be TRUE):
  1. Al abrir cualquier tipo o miembro publico de McpAuth en un IDE, aparecen comentarios XML con descripcion, parametros y ejemplos relevantes
  2. `dotnet pack src/McpAuth` genera un archivo `.nupkg` sin errores y el package contiene el XML de documentacion
  3. El `.nupkg` tiene metadata completo: id, version, descripcion, licencia, y URL del repositorio (verificable con unzip)
**Plans**: 1 plan

Plans:
- [x] 05-01-PLAN.md -- XML docs en DcrResponse + metadata de package en csproj + LICENSE + verificacion dotnet pack

### Phase 06: Developer Onboarding and Publishing
**Goal**: Un desarrollador nuevo puede descubrir la libreria, entender como usarla, configurar Keycloak desde cero, e instalar el package en su proyecto
**Depends on**: Phase 05
**Requirements**: DOC-02, DOC-03, KC-01, KC-02, PKG-03, PKG-04
**Success Criteria** (what must be TRUE):
  1. Un desarrollador que lee el README puede ir de cero a un servidor MCP protegido siguiendo el quickstart (instalar, configurar, decorar tools)
  2. `docs/usage.md` cubre el flujo completo: que es la libreria, como integrarla con Keycloak, y como verificar que funciona end-to-end
  3. `scripts/keycloak-create-realm.sh` crea un realm con DCR anonimo habilitado en una sola ejecucion, y si se ejecuta de nuevo no falla ni duplica recursos
  4. `scripts/publish-nuget.sh` empaqueta y publica McpAuth al feed de GitHub Packages, y el package es instalable con `dotnet add package McpAuth --source github`
**Plans**: 3 plans

Plans:
- [x] 06-01-PLAN.md -- README.md quickstart end-to-end + .env.example + .gitignore update
- [x] 06-02-PLAN.md -- docs/usage.md guia avanzada con opciones, arquitectura, verificacion y troubleshooting
- [x] 06-03-PLAN.md -- keycloak-create-realm.sh idempotente + publish-nuget.sh pipeline de publicacion

## Progress

**Execution Order:**
Phases execute in numeric order: 5 -> 6

| Phase | Milestone | Plans Complete | Status | Completed |
|-------|-----------|----------------|--------|-----------|
| 01. Foundation and DCR Spike | v1.0 | 2/2 | Complete | 2026-03-20 |
| 01.1. Keycloak + Cloudflare Tunnel | v1.0 | 2/2 | Complete | 2026-03-21 |
| 02. Discovery, Token Validation, DI | v1.0 | 2/2 | Complete | 2026-03-22 |
| 03. Tool-Level Authorization and DCR | v1.0 | 4/4 | Complete | 2026-03-22 |
| 04. Demo Server and E2E Validation | v1.0 | 2/2 | Complete | 2026-03-23 |
| 05. API Documentation and Package Build | v1.1 | 0/1 | Complete    | 2026-03-23 |
| 06. Developer Onboarding and Publishing | v1.1 | 3/3 | Complete    | 2026-03-24 |
