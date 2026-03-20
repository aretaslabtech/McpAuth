# DCR Spike: Keycloak y Casdoor como alternativas a LogTo

## Objetivo

LogTo no soporta Dynamic Client Registration anónimo (RFC 7591) — confirmado en `dcr-logto-spike.md`.
Este spike evalúa dos alternativas open-source que corren en Docker.

**Fecha:** 2026-03-20
**Versiones probadas:** Keycloak latest (`quay.io/keycloak/keycloak:latest`), Casdoor all-in-one latest (`casbin/casdoor-all-in-one:latest`)

---

## Keycloak

### Setup Docker

```bash
docker run -d --name keycloak \
  -p 8080:8080 \
  -e KC_BOOTSTRAP_ADMIN_USERNAME=admin \
  -e KC_BOOTSTRAP_ADMIN_PASSWORD=admin \
  quay.io/keycloak/keycloak:latest \
  start-dev
```

Tiempo de arranque: ~20s. Listo cuando `GET /realms/master` devuelve HTTP 200.

### 1. OIDC Discovery

```bash
curl -s http://localhost:8080/realms/master/.well-known/openid-configuration | jq .registration_endpoint
```

**Respuesta:**
```
"http://localhost:8080/realms/master/clients-registrations/openid-connect"
```

✓ `registration_endpoint` está presente en el discovery.

### 2. DCR anónimo — comportamiento por defecto

**Comando:**
```bash
curl -s -w "\n%{http_code}" -X POST \
  "http://localhost:8080/realms/master/clients-registrations/openid-connect" \
  -H "Content-Type: application/json" \
  -d '{
    "client_name": "MCP Dice Server Test",
    "redirect_uris": ["http://localhost:3000/callback"],
    "grant_types": ["authorization_code"],
    "response_types": ["code"],
    "token_endpoint_auth_method": "none"
  }'
```

**HTTP Status:** 403

**Respuesta:**
```json
{
  "error": "insufficient_scope",
  "error_description": "Policy 'Trusted Hosts' rejected request to client-registration service. Details: Host not trusted."
}
```

**Análisis:** Por defecto, Keycloak en modo dev tiene una política "Trusted Hosts" en el endpoint de registro anónimo que bloquea todas las peticiones. Esta es probablemente la causa del fallo previo con Keycloak.

### 3. DCR anónimo — tras eliminar la política Trusted Hosts

La política "Trusted Hosts" se puede eliminar vía Admin API:

```bash
# Obtener token de admin
ADMIN_TOKEN=$(curl -s -X POST http://localhost:8080/realms/master/protocol/openid-connect/token \
  -d "client_id=admin-cli&username=admin&password=admin&grant_type=password" | jq -r '.access_token')

# Eliminar política Trusted Hosts (id obtenido via GET /admin/realms/master/components?type=...ClientRegistrationPolicy)
curl -X DELETE \
  "http://localhost:8080/admin/realms/master/components/{trusted-hosts-policy-id}" \
  -H "Authorization: Bearer $ADMIN_TOKEN"
```

**DCR anónimo tras eliminar la política:**

**HTTP Status:** 201

**Respuesta (campos relevantes):**
```json
{
  "client_id": "f2feca3d-7ca6-4e10-8c24-77c34948b340",
  "client_name": "MCP Dice Server",
  "redirect_uris": ["http://localhost:3000/callback"],
  "registration_access_token": "eyJhbGci..."
}
```

El `registration_access_token` tiene `"registration_auth": "anonymous"` — confirma registro verdaderamente anónimo.

### Conclusión Keycloak

**Soporta DCR anónimo: SÍ — con configuración**

| Aspecto | Detalle |
|---------|---------|
| `registration_endpoint` en discovery | ✓ Presente |
| DCR anónimo out-of-the-box | ✗ Bloqueado por Trusted Hosts |
| DCR anónimo tras config | ✓ HTTP 201 |
| RFC 7591 compliant | ✓ |
| Docker | `quay.io/keycloak/keycloak:latest` + `start-dev` |
| Complejidad | Media — requiere eliminar política vía Admin API al inicio |

**Gotcha:** La política "Trusted Hosts" es la razón por la que los intentos previos fallaban con 403. Hay que eliminarla o configurarla con los hosts permitidos antes de que cualquier cliente pueda registrarse anónimamente.

---

## Casdoor

### Setup Docker

Casdoor requiere MySQL. La imagen `casbin/casdoor-all-in-one` incluye todo:

```bash
docker run -d --name casdoor \
  -p 8000:8000 \
  casbin/casdoor-all-in-one:latest
```

Tiempo de arranque: ~5s. La imagen all-in-one incluye base de datos embebida.

### 1. OIDC Discovery

```bash
curl -s http://localhost:8000/.well-known/openid-configuration | jq .registration_endpoint
```

**Respuesta:**
```
"http://localhost:8000/api/oauth/register"
```

✓ `registration_endpoint` está presente en el discovery.

### 2. DCR anónimo — comportamiento por defecto

**Comando:**
```bash
curl -s -w "\n%{http_code}" -X POST \
  "http://localhost:8000/api/oauth/register" \
  -H "Content-Type: application/json" \
  -d '{
    "client_name": "MCP Dice Server Test",
    "redirect_uris": ["http://localhost:3000/callback"],
    "grant_types": ["authorization_code"],
    "response_types": ["code"],
    "token_endpoint_auth_method": "none"
  }'
```

**HTTP Status:** 201

**Respuesta:**
```json
{
  "client_id": "fec98f9baa38ce50e32a",
  "client_secret": "334c7a0fc63f6a17e44a9cee346c6147b883bd6a",
  "client_id_issued_at": 1774047842,
  "client_name": "MCP Dice Server Test",
  "redirect_uris": ["http://localhost:3000/callback"],
  "grant_types": ["authorization_code"],
  "response_types": ["code"],
  "token_endpoint_auth_method": "none",
  "application_type": "web"
}
```

✓ DCR anónimo funciona **out-of-the-box**, sin configuración adicional.

### Conclusión Casdoor

**Soporta DCR anónimo: SÍ — sin configuración**

| Aspecto | Detalle |
|---------|---------|
| `registration_endpoint` en discovery | ✓ Presente |
| DCR anónimo out-of-the-box | ✓ HTTP 201 |
| RFC 7591 compliant | ✓ |
| Docker | `casbin/casdoor-all-in-one:latest` (una sola imagen) |
| Complejidad | Baja — un solo `docker run`, sin configuración extra |

---

## Comparación final

| Servidor | DCR anónimo | Config requerida | Docker | Arranque |
|----------|-------------|-----------------|--------|----------|
| **LogTo** | ✗ No | — | Sí | ~10s |
| **Keycloak** | ✓ Con config | Eliminar Trusted Hosts policy | `quay.io/keycloak/keycloak:latest start-dev` | ~20s |
| **Casdoor** | ✓ Nativo | Ninguna | `casbin/casdoor-all-in-one:latest` | ~5s |

## Recomendación

**Casdoor** es la alternativa más directa: DCR anónimo funciona sin ninguna configuración adicional, la imagen all-in-one simplifica el deployment, y el arranque es más rápido.

**Keycloak** es viable pero requiere un paso de configuración post-arranque (eliminar la política Trusted Hosts), lo que complica la automatización en tests de integración.

### Docker Compose recomendado (Casdoor)

```yaml
services:
  casdoor:
    image: casbin/casdoor-all-in-one:latest
    ports:
      - "8000:8000"
    restart: unless-stopped
```

### Impacto en el diseño de McpAuth

Si se adopta Casdoor (o Keycloak con config), la librería `McpAuth` puede implementar DCR completo:
- `POST {registration_endpoint}` con los metadatos del cliente
- Almacenar el `client_id` devuelto en configuración
- Renovar el registro si el servidor lo requiere (vía `registration_access_token`)
