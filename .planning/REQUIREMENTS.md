# Requirements: MCP OAuth2 Library para C#

**Defined:** 2026-03-23
**Core Value:** Un desarrollador que crea un nuevo servidor MCP solo tiene que preocuparse por la lógica de sus tools — la autenticación OAuth2 completa ya está resuelta en la librería.

## v1.1 Requirements

### Package

- [ ] **PKG-01**: El package `McpAuth` se publica en GitHub Packages con metadata completo (id, versión, descripción, licencia, URL del repo)
- [ ] **PKG-02**: `dotnet pack` genera el `.nupkg` correctamente con los docs XML incluidos
- [ ] **PKG-03**: Script `scripts/publish-nuget.sh` empaqueta y publica al feed de GitHub Packages
- [ ] **PKG-04**: Un nuevo proyecto puede instalar el package con `dotnet add package McpAuth --source github`

### Documentación

- [ ] **DOC-01**: Todos los tipos y miembros públicos de `McpAuth` tienen comentarios XML `///` (IntelliSense completo)
- [ ] **DOC-02**: `README.md` incluye quickstart: instalar package, llamar `AddMcpOAuth2()`, decorar tool con `[McpAuthorize]`, referencia al DiceServer
- [ ] **DOC-03**: `docs/usage.md` cubre el flujo completo: qué es la librería, cómo integrarla, cómo verificar que funciona

### Keycloak Scripts

- [ ] **KC-01**: `scripts/keycloak-create-realm.sh` crea un realm desde cero con DCR anónimo habilitado (elimina Trusted Hosts policy)
- [ ] **KC-02**: El script es idempotente: si el realm ya existe, verifica su configuración sin fallar

## v2 Requirements

- Multi-tenant: soporte para múltiples authorization servers
- Logging estructurado configurable de eventos de auth
- Health check endpoint que verifica conectividad con el Authorization Server
- GitHub Actions CI/CD para publicación automática al hacer push de un tag

## Out of Scope

| Feature | Reason |
|---------|--------|
| Publicación en nuget.org público | Feed privado GitHub Packages es suficiente para v1.1 |
| Documentación site (docfx/mkdocs) | README + docs/usage.md cubre las necesidades actuales |
| Proyecto de ejemplo separado | DiceServer ya sirve como referencia de implementación |
| GitHub Actions CI/CD | Publicación manual con script por ahora |

## Traceability

| Requirement | Phase | Status |
|-------------|-------|--------|
| PKG-01 | Phase 5 | Pending |
| PKG-02 | Phase 5 | Pending |
| PKG-03 | Phase 5 | Pending |
| PKG-04 | Phase 5 | Pending |
| DOC-01 | Phase 5 | Pending |
| DOC-02 | Phase 6 | Pending |
| DOC-03 | Phase 6 | Pending |
| KC-01 | Phase 6 | Pending |
| KC-02 | Phase 6 | Pending |

**Coverage:**
- v1.1 requirements: 9 total
- Mapped to phases: 9
- Unmapped: 0 ✓

---
*Requirements defined: 2026-03-23*
*Last updated: 2026-03-23 after initial definition*
