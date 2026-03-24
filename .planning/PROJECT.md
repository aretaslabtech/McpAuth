# MCP OAuth2 Library para C#

## What This Is

Librería C# reutilizable que implementa el estándar OAuth2 de Model Context Protocol (MCP), incluyendo registro dinámico de clientes (RFC 7591). El objetivo es encapsular toda la complejidad del flujo OAuth2 de MCP una sola vez, para que futuros servidores MCP solo tengan que referenciar la librería y declarar qué tools son protegidas. El proyecto de demostración es un servidor de dados con una tool pública (`roll_d6`) y una protegida (`roll_xdy`), validado end-to-end contra Keycloak productivo.

## Core Value

Un desarrollador que crea un nuevo servidor MCP solo tiene que preocuparse por la lógica de sus tools — la autenticación OAuth2 completa ya está resuelta en la librería.

## Requirements

### Validated

- ✓ **Keycloak como authorization server** — corriendo en VPS productivo, accesible en `https://auth.aretaslab.tech` via Cloudflare Tunnel. Realm `mcp-dice` con DCR anónimo habilitado. — v1.0
- ✓ **Librería C# que abstrae el flujo OAuth2** — `AddMcpOAuth2()` + `MapMcpOAuth2Metadata()` encapsulan toda la complejidad. DI surface completa con un solo call. — v1.0
- ✓ **Validación JWT local contra Keycloak** — JWT Bearer nativo, `iss`/`aud`/`exp`/firma verificados, ClockSkew configurable (1 min default), caché JWKS reactivo. — v1.0
- ✓ **Endpoint `/.well-known/oauth-protected-resource`** — RFC 9728, devuelve JSON con `authorization_servers` apuntando a Keycloak. — v1.0
- ✓ **Registro dinámico de clientes (DCR, RFC 7591)** — `DcrHostedService` ejecuta al startup, persiste `client_id` en JSON local, reutiliza si ya existe. — v1.0
- ✓ **Atributo `[McpAuthorize]` con scope checking** — `McpAuthorizationFilter` implementado como `ICallToolFilter`, autoriza por tool de forma independiente. — v1.0
- ✓ **`IMcpAuthContext` DI bridge** — Scoped factory resuelve el contexto per-request desde `HttpContext.Items["McpAuthContext"]` set por el filtro. — v1.0
- ✓ **Tools pública y protegida coexisten** — `roll_d6` pública, `roll_xdy` con `[McpAuthorize(Scope = "dice:roll")]`, sin `RequireAuthorization` global. — v1.0
- ✓ **Demo server funcional end-to-end** — DiceServer validado E2E: DCR → token con `dice:roll` scope + `aud=dice-server` → tool pública → tool protegida. 5/5 checks pasan contra `auth.aretaslab.tech`. — v1.0
- ✓ **XML doc comments en toda la API pública de McpAuth** — `DcrResponse` documentado, `WarningsAsErrors=CS1591` garantiza cobertura completa. — v1.1 (Phase 05)
- ✓ **NuGet package buildeable con metadata correcto** — `Aretaslab.McpAuth` v1.1.0 con PackageId, licencia MIT, URLs de repo, y `McpAuth.xml` incluido en el `.nupkg`. — v1.1 (Phase 05)
- ✓ **README end-to-end completo** — Quickstart en 6 pasos (Keycloak, install, configure, decorate, run, verify). Audiencia: desarrollador que conoce MCP. Texto limpio sin badges. — v1.1 (Phase 06)
- ✓ **docs/usage.md guía avanzada** — 505 líneas: todas las opciones `McpAuthOptions`, arquitectura interna (DCR + filtro), verificación con curl, troubleshooting, feed GitHub Packages. — v1.1 (Phase 06)
- ✓ **`scripts/keycloak-create-realm.sh` idempotente** — Crea realm + elimina Trusted Hosts + scope + mapper, parametrizable via env vars, re-verifica y corrige, imprime endpoints al final. — v1.1 (Phase 06)
- ✓ **`scripts/publish-nuget.sh` pipeline completo** — build → test → bump patch version → pack → push a GitHub Packages. Credenciales via `.env`. — v1.1 (Phase 06)

## Milestone v1.1 Developer Experience — COMPLETO

**Goal:** Hacer la librería consumible por otros desarrolladores — package publicado, API documentada, y guía completa para configurar Keycloak y arrancar un servidor MCP protegido.

**Validado en Phase 06 (2026-03-24).** Todos los requisitos DOC-02, DOC-03, KC-01, KC-02, PKG-03, PKG-04 verificados. 12/12 must-haves pasados.

### Pendiente (UAT manual con entorno real)

- [ ] Publicar `Aretaslab.McpAuth` a GitHub Packages con `scripts/publish-nuget.sh` (requiere PAT con `write:packages`)
- [ ] Verificar que el package es instalable con `dotnet add package Aretaslab.McpAuth --source github`
- [ ] Ejecutar `scripts/keycloak-create-realm.sh` en `auth.aretaslab.tech` con realm nuevo y verificar idempotencia
- [ ] Soporte para múltiples authorization servers (multi-tenant)
- [ ] Logging estructurado configurable de eventos de auth
- [ ] Health check endpoint que verifica conectividad con el Authorization Server

### Out of Scope

- UI de administración — fuera del alcance de una librería
- PKCE gestionado por el servidor — responsabilidad del cliente MCP
- Device Authorization Grant — no requerido para el caso de uso actual
- Token introspection — JWT local es más idiomático en .NET y suficiente
- Offline mode — no aplica para auth en tiempo real

## Context

- **Auth server**: Keycloak en VPS productivo (`https://auth.aretaslab.tech`), realm `mcp-dice`. Reemplaza LogTo (no soporta DCR anónimo).
- **Estado actual (v1.0)**: Librería funcional con 41 archivos C#, ~2,808 LOC. 87+ tests pasando. Scripts de setup Keycloak y validación E2E incluidos.
- **Stack**: .NET 9, ASP.NET Core Minimal APIs, `ModelContextProtocol` + `ModelContextProtocol.AspNetCore` 1.1.0 (prerelease).
- El estándar MCP define un perfil OAuth2 con DCR. La librería lo oculta completamente — un servidor MCP nuevo solo llama `AddMcpOAuth2()` y decora sus tools con `[McpAuthorize]`.

## Constraints

- **Auth server**: Keycloak en VPS (`https://auth.aretaslab.tech`) — realm `mcp-dice` con DCR anónimo habilitado.
- **Estándar**: Debe seguir la especificación MCP OAuth2 (no inventar flows propios)
- **Reutilizable**: La librería debe ser usable en cualquier servidor MCP futuro con mínima configuración

## Key Decisions

| Decision | Rationale | Outcome |
|----------|-----------|---------|
| Keycloak como authorization server | LogTo no soporta DCR anónimo (RFC 7591). Keycloak sí, y tiene Admin API madura para sync con Stripe. | ✓ v1.0 |
| Librería separada del servidor demo | Permite reutilización en futuros MCPs | ✓ v1.0 |
| Demo con tools de dados | Caso simple que aísla la complejidad de auth | ✓ v1.0 |
| JWT Bearer local (no token introspection) | Más rápido, sin credenciales de servidor, idiomático en .NET | ✓ v1.0 |
| `AddMcpOAuth2()` devuelve `IMcpOAuth2Builder` | Surface fluent para extensiones futuras | ✓ v1.0 |
| `McpAuthorizationFilter` como `ICallToolFilter` (no middleware global) | Permite granularidad por tool: pública sin auth, protegida con scope | ✓ v1.0 |
| `IMcpAuthContext` via `IHttpContextAccessor` bridge | Evita acoplamiento directo al HttpContext en el código de la tool | ✓ v1.0 |
| `Audience` opcional en `McpAuthOptions` | DCR devuelve `client_id`, no `audience`; el servidor configura audience separado | ✓ v1.0 |

---
*Last updated: 2026-03-23 — Phase 05 complete: XML docs + NuGet package build*
