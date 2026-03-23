# MCP OAuth2 Library para C#

## What This Is

Librería C# reutilizable que implementa el estándar OAuth2 de Model Context Protocol (MCP), incluyendo registro dinámico de clientes (RFC 7591). El objetivo es encapsular toda la complejidad del flujo OAuth2 de MCP una sola vez, para que futuros servidores MCP solo tengan que referenciar la librería y declarar qué tools son protegidas. Como proyecto de demostración, incluye un servidor MCP con dos tools de dados: una pública (1d6) y una protegida (XdY).

## Core Value

Un desarrollador que crea un nuevo servidor MCP solo tiene que preocuparse por la lógica de sus tools — la autenticación OAuth2 completa ya está resuelta en la librería.

## Requirements

### Validated

- [x] **Keycloak como authorization server** — corriendo en VPS productivo, accesible en `https://auth.aretaslab.tech` via Cloudflare Tunnel. Realm `mcp-dice` con DCR anónimo habilitado. *Validado en Phase 01.1*
- [x] **Librería C# que abstrae el flujo OAuth2** — `AddMcpOAuth2()` + `MapMcpOAuth2Metadata()` encapsulan toda la complejidad. DI surface completa con un solo call. *Validado en Phase 02*
- [x] **Validación JWT local contra Keycloak** — JWT Bearer nativo, `iss`/`aud`/`exp`/firma verificados, ClockSkew configurable (1 min default), caché JWKS reactivo. *Validado en Phase 02*
- [x] **Endpoint `/.well-known/oauth-protected-resource`** — RFC 9728, devuelve JSON con `authorization_servers` apuntando a Keycloak. *Validado en Phase 02*
- [x] **Registro dinámico de clientes (DCR, RFC 7591)** — `DcrHostedService` ejecuta al startup, persiste `client_id` en JSON local, reutiliza si ya existe. *Validado en Phase 03*
- [x] **Atributo `[McpAuthorize]` con scope checking** — `McpAuthorizationFilter` implementado como `ICallToolFilter`, autoriza por tool de forma independiente. *Validado en Phase 03*
- [x] **IMcpAuthContext DI bridge** — `IMcpAuthContext` scoped resuelve el contexto per-request desde `HttpContext.Items["McpAuthContext"]` set por el filtro. *Validado en Phase 03*
- [x] **Tools pública y protegida coexisten** — 1d6 pública, XdY con `[McpAuthorize]`, sin `RequireAuthorization` global. *Validado en Phase 03*

### Active

- [x] **El servidor MCP de dados sirve como proyecto de demo funcional end-to-end con Keycloak real** — DiceServer validado E2E: DCR → token con `dice:roll` scope + `aud=dice-server` → `roll_d6` público → `roll_xd_y` protegido. 5/5 checks pasan contra `auth.aretaslab.tech`. *Validado en Phase 04*
- [ ] Compatible con cualquier cliente MCP que siga el estándar

### Out of Scope

- Multi-tenant / múltiples authorization servers — de momento solo LogTo local
- UI de administración — sin panel web
- Persistencia de tokens entre reinicios — estado en memoria es suficiente para demo
- SDK propio de MCP — se usa el SDK oficial de C# si existe, o se implementa sobre HTTP

## Context

- El authorization server es **LogTo**, instalado en la máquina local. Implementa OAuth2 con soporte de Dynamic Client Registration.
- El estándar MCP define un perfil OAuth2 con registro dinámico de clientes. La especificación es compleja; la librería debe ocultarla completamente.
- El proyecto de dados es el banco de pruebas: una tool sin auth y otra con auth, para validar que la librería funciona end-to-end.
- Plataforma: .NET / C#. Sin restricciones de versión aún, pero se preferirá la LTS más reciente.

## Constraints

- **Auth server**: Keycloak en VPS (`https://auth.aretaslab.tech`) — reemplaza LogTo. Realm `mcp-dice` con DCR anónimo habilitado.
- **Estándar**: Debe seguir la especificación MCP OAuth2 (no inventar flows propios)
- **Reutilizable**: La librería debe ser usable en cualquier servidor MCP futuro con mínima configuración

## Key Decisions

| Decision | Rationale | Outcome |
|----------|-----------|---------|
| Keycloak como authorization server | LogTo no soporta DCR anónimo (RFC 7591). Keycloak sí, y tiene Admin API madura para sync con Stripe. | ✓ Phase 01.1 |
| Librería separada del servidor demo | Permite reutilización en futuros MCPs | ✓ Phase 02 |
| Demo con tools de dados | Caso simple que aísla la complejidad de auth | ◆ Phase 04 |
| JWT Bearer local (no token introspection) | Más rápido, sin credenciales de servidor, idiomático en .NET | ✓ Phase 02 |
| `AddMcpOAuth2()` devuelve `IMcpOAuth2Builder` | Surface fluent para extensiones futuras (Phase 3: DCR, autorización por tool) | ✓ Phase 02 |

## Evolution

Este documento evoluciona en cada transición de fase.

**Después de cada fase** (via `/gsd:transition`):
1. ¿Requisitos invalidados? → Mover a Out of Scope con razón
2. ¿Requisitos validados? → Mover a Validated con referencia de fase
3. ¿Nuevos requisitos emergieron? → Agregar a Active
4. ¿Decisiones que registrar? → Agregar a Key Decisions

---
*Last updated: 2026-03-22 after Phase 03 — per-tool authorization ([McpAuthorize]), DCR startup registration, and IMcpAuthContext DI bridge complete. 72/72 tests passing.*
