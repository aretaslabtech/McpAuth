# Requirements: MCP OAuth2 Library para C#

**Defined:** 2026-03-23
**Core Value:** Un desarrollador que crea un nuevo servidor MCP solo tiene que preocuparse por la logica de sus tools -- la autenticacion OAuth2 completa ya esta resuelta en la libreria.

## v1.1 Requirements

### Package

- [x] **PKG-01**: El package `McpAuth` se publica en GitHub Packages con metadata completo (id, version, descripcion, licencia, URL del repo)
- [x] **PKG-02**: `dotnet pack` genera el `.nupkg` correctamente con los docs XML incluidos
- [x] **PKG-03**: Script `scripts/publish-nuget.sh` empaqueta y publica al feed de GitHub Packages
- [x] **PKG-04**: Un nuevo proyecto puede instalar el package con `dotnet add package McpAuth --source github`

### Documentacion

- [x] **DOC-01**: Todos los tipos y miembros publicos de `McpAuth` tienen comentarios XML `///` (IntelliSense completo)
- [x] **DOC-02**: `README.md` incluye quickstart: instalar package, llamar `AddMcpOAuth2()`, decorar tool con `[McpAuthorize]`, referencia al DiceServer
- [x] **DOC-03**: `docs/usage.md` cubre el flujo completo: que es la libreria, como integrarla, como verificar que funciona

### Keycloak Scripts

- [x] **KC-01**: `scripts/keycloak-create-realm.sh` crea un realm desde cero con DCR anonimo habilitado (elimina Trusted Hosts policy)
- [x] **KC-02**: El script es idempotente: si el realm ya existe, verifica su configuracion sin fallar

## v2 Requirements

- Multi-tenant: soporte para multiples authorization servers
- Logging estructurado configurable de eventos de auth
- Health check endpoint que verifica conectividad con el Authorization Server
- GitHub Actions CI/CD para publicacion automatica al hacer push de un tag

## Out of Scope

| Feature | Reason |
|---------|--------|
| Publicacion en nuget.org publico | Feed privado GitHub Packages es suficiente para v1.1 |
| Documentacion site (docfx/mkdocs) | README + docs/usage.md cubre las necesidades actuales |
| Proyecto de ejemplo separado | DiceServer ya sirve como referencia de implementacion |
| GitHub Actions CI/CD | Publicacion manual con script por ahora |

## Traceability

| Requirement | Phase | Status |
|-------------|-------|--------|
| PKG-01 | Phase 05 | Complete |
| PKG-02 | Phase 05 | Complete |
| PKG-03 | Phase 06 | Complete |
| PKG-04 | Phase 06 | Complete |
| DOC-01 | Phase 05 | Complete |
| DOC-02 | Phase 06 | Complete |
| DOC-03 | Phase 06 | Complete |
| KC-01 | Phase 06 | Complete |
| KC-02 | Phase 06 | Complete |

**Coverage:**
- v1.1 requirements: 9 total
- Mapped to phases: 9
- Unmapped: 0

---
*Requirements defined: 2026-03-23*
*Last updated: 2026-03-23 -- roadmap created, traceability updated*
