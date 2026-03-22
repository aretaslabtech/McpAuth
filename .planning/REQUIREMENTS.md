# Requirements: MCP OAuth2 Library para C#

**Defined:** 2026-03-20
**Core Value:** Un desarrollador que crea un nuevo servidor MCP solo tiene que preocuparse por la lógica de sus tools — la autenticación OAuth2 completa ya está resuelta en la librería.

## v1 Requirements

### Infraestructura

- [x] **INFRA-01**: La solución está estructurada como dos proyectos: librería (`McpAuth`) y demo server (`DiceServer`)
- [x] **INFRA-02**: El proyecto usa .NET 9 como target framework
- [x] **INFRA-03**: La librería referencia `ModelContextProtocol` y `ModelContextProtocol.AspNetCore` (NuGet prerelease)

### Discovery y Metadata

- [x] **DISC-01**: La librería expone automáticamente el endpoint `/.well-known/oauth-protected-resource` (RFC 9728) cuando se llama `MapMcpOAuth2Metadata()`
- [x] **DISC-02**: El endpoint PRM incluye el `authorization_server` apuntando a LogTo
- [x] **DISC-03**: La librería descubre automáticamente los metadatos del Authorization Server (RFC 8414) desde la URL de LogTo configurada

### Validación de Tokens

- [x] **TOKEN-01**: La librería valida tokens JWT localmente (sin llamar al auth server) usando JWKS del Authorization Server
- [x] **TOKEN-02**: La validación verifica `iss` (issuer), `aud` (audience), `exp` (expiración) y firma criptográfica
- [x] **TOKEN-03**: La validación de `aud` es obligatoria y explícita (no usa el default inseguro de Microsoft.IdentityModel)
- [x] **TOKEN-04**: El ClockSkew se configura explícitamente (no usar el default de 5 minutos)
- [x] **TOKEN-05**: Las claves JWKS se cachean y se rotan automáticamente cuando cambian

### Autorización por Tool

- [x] **AUTH-01**: La librería provee el atributo `[McpAuthorize]` para marcar tools individuales como protegidas
- [x] **AUTH-02**: El atributo `[McpAuthorize]` acepta un parámetro `Scope` para requerir scopes específicos
- [x] **AUTH-03**: Un servidor MCP puede tener tools públicas y protegidas simultáneamente en el mismo servidor
- [x] **AUTH-04**: Una tool sin `[McpAuthorize]` es pública (accesible sin token)
- [x] **AUTH-05**: Cuando una tool protegida es invocada sin token válido, devuelve error estándar MCP con código 401
- [x] **AUTH-06**: La librería expone `IMcpAuthContext` para que el código de la tool acceda a los claims del token (usuario, scopes)

### Dynamic Client Registration (DCR)

- [ ] **DCR-01**: Se realiza un spike inicial para verificar si LogTo soporta DCR anónimo (RFC 7591) antes de implementar el flujo completo
- [x] **DCR-02**: Si LogTo soporta DCR anónimo: la librería registra automáticamente el cliente MCP al arrancar
- [x] **DCR-03**: El client_id registrado se persiste (archivo local o config) para no re-registrar en cada arranque
- [x] **DCR-04**: Si LogTo no soporta DCR anónimo: se documenta la estrategia alternativa (Management API o registro manual)

### DI y Configuración

- [x] **DI-01**: La librería se configura con una sola llamada `AddMcpOAuth2(options => ...)` en el `Program.cs`
- [x] **DI-02**: La configuración mínima requerida es solo la URL del Authorization Server (LogTo)
- [x] **DI-03**: La librería provee la llamada `MapMcpOAuth2Metadata()` para registrar los endpoints de discovery

### Demo Server (Dados)

- [ ] **DEMO-01**: El servidor de demo implementa una tool pública `roll_d6` que lanza 1 dado de 6 caras y retorna el resultado
- [ ] **DEMO-02**: El servidor de demo implementa una tool protegida `roll_xdy` que acepta parámetros `x` (número de dados) e `y` (número de caras) y retorna los resultados individuales y la suma
- [ ] **DEMO-03**: `roll_xdy` está marcada con `[McpAuthorize]` y requiere un token válido para ejecutarse
- [ ] **DEMO-04**: El demo server arranca y se puede conectar desde cualquier cliente MCP compatible
- [ ] **DEMO-05**: El flujo completo funciona end-to-end: cliente obtiene token de LogTo → llama `roll_xdy` con Bearer token → obtiene resultado

## v2 Requirements

### Empaquetado

- **PKG-01**: La librería se publica como NuGet package
- **PKG-02**: La librería incluye documentación XML para IntelliSense

### Features Adicionales

- **ADV-01**: Soporte para múltiples authorization servers (multi-tenant)
- **ADV-02**: Introspección de tokens (alternativa a validación local)
- **ADV-03**: Logging estructurado configurable de eventos de auth
- **ADV-04**: Health check endpoint que verifica conectividad con el Authorization Server

## Out of Scope

| Feature | Reason |
|---------|--------|
| Panel de administración / UI | Fuera del alcance de una librería |
| PKCE gestionado por el servidor | Es responsabilidad del cliente MCP, no del servidor |
| Multi-tenant en v1 | Complejidad innecesaria para establecer el patrón base |
| Publicar NuGet en v1 | El objetivo es validar la arquitectura, no distribuir |
| Device Authorization Grant | No requerido para el caso de uso actual |
| Token introspection | JWT local es más idiomático en .NET y suficiente |

## Traceability

Which phases cover which requirements. Updated during roadmap creation.

| Requirement | Phase | Status |
|-------------|-------|--------|
| INFRA-01 | Phase 1 | Complete |
| INFRA-02 | Phase 1 | Complete |
| INFRA-03 | Phase 1 | Complete |
| DCR-01 | Phase 1 | Pending |
| DISC-01 | Phase 2 | Complete |
| DISC-02 | Phase 2 | Complete |
| DISC-03 | Phase 2 | Complete |
| TOKEN-01 | Phase 2 | Complete |
| TOKEN-02 | Phase 2 | Complete |
| TOKEN-03 | Phase 2 | Complete |
| TOKEN-04 | Phase 2 | Complete |
| TOKEN-05 | Phase 2 | Complete |
| DI-01 | Phase 2 | Complete |
| DI-02 | Phase 2 | Complete |
| DI-03 | Phase 2 | Complete |
| AUTH-01 | Phase 3 | Complete |
| AUTH-02 | Phase 3 | Complete |
| AUTH-03 | Phase 3 | Complete |
| AUTH-04 | Phase 3 | Complete |
| AUTH-05 | Phase 3 | Complete |
| AUTH-06 | Phase 3 | Complete |
| DCR-02 | Phase 3 | Complete |
| DCR-03 | Phase 3 | Complete |
| DCR-04 | Phase 3 | Complete |
| DEMO-01 | Phase 4 | Pending |
| DEMO-02 | Phase 4 | Pending |
| DEMO-03 | Phase 4 | Pending |
| DEMO-04 | Phase 4 | Pending |
| DEMO-05 | Phase 4 | Pending |

**Coverage:**
- v1 requirements: 29 total
- Mapped to phases: 29
- Unmapped: 0 ✓

---
*Requirements defined: 2026-03-20*
*Last updated: 2026-03-20 after initial definition*
