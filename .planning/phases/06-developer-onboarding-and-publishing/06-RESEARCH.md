# Phase 06: Developer Onboarding and Publishing - Research

**Researched:** 2026-03-23
**Domain:** Developer documentation, Keycloak provisioning scripts, NuGet package publishing
**Confidence:** HIGH

## Summary

Esta fase produce cuatro entregables independientes: README.md (quickstart end-to-end), docs/usage.md (guia avanzada), keycloak-create-realm.sh (script idempotente de provisioning), y publish-nuget.sh (empaquetado y publicacion a GitHub Packages). Todos los patrones necesarios ya existen en el codebase: el script `keycloak-setup-dice-scope.sh` establece el patron idempotente de Admin API, `e2e-validate.sh` tiene los comandos curl de referencia, y `McpAuth.csproj` ya tiene el metadata NuGet correcto desde Phase 05.

La API publica de McpAuth es compacta (3 extension methods, 1 atributo, 7 opciones configurables), lo que permite documentacion exhaustiva sin exceso. El PackageId es `Aretaslab.McpAuth` y la version actual es `1.1.0`. GitHub Packages requiere un PAT clasico con scope `write:packages` y el feed URL es `https://nuget.pkg.github.com/OWNER/index.json`.

**Primary recommendation:** Dividir en 3-4 planes independientes por entregable (docs, script Keycloak, script publish, verificacion final) para mantener commits atomicos y permitir validacion incremental.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- **D-01:** Lector objetivo: desarrollador .NET que conoce MCP y quiere anadir auth. No se explica que es MCP.
- **D-02:** El quickstart es end-to-end: incluye configurar Keycloak con el script, instalar el package, configurar el servidor, y decorar tools — no asume Keycloak previo.
- **D-03:** Documento completo (no una pagina minima con links). Cubre todo lo necesario para ir de cero a servidor MCP protegido funcional.
- **D-04:** Texto limpio — sin badges, sin diagramas. Solo prosa y bloques de codigo.
- **D-05:** docs/usage.md cubre opciones avanzadas de McpAuthOptions (ClockSkew, JwksCacheInterval, RequireHttpsMetadata, ScopesSupported), verificacion E2E con curl, y troubleshooting.
- **D-06:** Incluye seccion de arquitectura interna: como funciona DCR (DcrHostedService registra el cliente al arrancar), como funciona el filtro de autorizacion (McpAuthorizationFilter + [McpAuthorize]), y el flujo JWT Bearer end-to-end.
- **D-07:** Incluye seccion "Verificacion" con comandos concretos: curl al endpoint /.well-known/oauth-protected-resource, curl al tool publico (sin token), curl al tool protegido (sin token -> 401, con token valido -> 200).
- **D-08:** Incluye seccion de troubleshooting con errores comunes.
- **D-09:** El script crea la infraestructura completa del realm: crear realm, eliminar politica Trusted Hosts (DCR anonimo), crear client scope con el nombre parametrizado, crear audience mapper, y anadir el scope como default.
- **D-10:** Parametros obligatorios via variables de entorno: KC_REALM, KC_AUDIENCE, KC_SCOPE. KC_URL, KC_ADMIN_USER, KC_ADMIN_PASSWORD tambien parametrizables con defaults.
- **D-11:** Idempotencia: re-verifica cada recurso y corrige si algo cambio. No "skip si existe" — verifica el estado y aplica los cambios necesarios para llegar al estado deseado.
- **D-12:** Al terminar, el script imprime los endpoints activos: discovery URL, authorization endpoint, token endpoint, DCR endpoint, Admin API URL.
- **D-13:** El script absorbe la logica de keycloak-setup-dice-scope.sh — reutiliza el mismo patron y anade la creacion de realm y eliminacion de Trusted Hosts.
- **D-14:** Credenciales via archivo .env en la raiz del repo (no versionado): GITHUB_TOKEN, GITHUB_OWNER. El script hace source .env al arrancar.
- **D-15:** El script ejecuta en orden: bump de version en McpAuth.csproj -> dotnet build -> dotnet test -> dotnet pack -> dotnet nuget push. Si cualquier paso falla, se detiene.
- **D-16:** Bump de version automatico: el script incrementa el patch version en McpAuth.csproj antes de empaquetar.
- **D-17:** docs/usage.md explica como el instalador anade el feed: dotnet nuget add source.

### Claude's Discretion
- Errores concretos a incluir en troubleshooting (identificar desde el codigo y spikes)
- Formato exacto del .env.example que se versiona como referencia
- Si el script de publicacion crea un commit git con la nueva version o solo modifica el csproj
- Orden exacto de secciones dentro de README y docs/usage.md

### Deferred Ideas (OUT OF SCOPE)
- GitHub Actions para publicacion automatica al hacer push de un tag — v2 backlog
- PackageReadmeFile en el csproj — puede anadirse opcionalmente si el planner lo considera trivial
- Publicacion en nuget.org publico — fuera de scope v1.1
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| DOC-02 | README.md incluye quickstart: instalar package, llamar AddMcpOAuth2(), decorar tool con [McpAuthorize], referencia al DiceServer | API surface completa documentada: AddMcpOAuth2 (extension method), AddAuthorizationFilters (builder method), MapMcpOAuth2Metadata (endpoint), McpAuthorize (attribute), McpAuthorizationFilter.Create() (filter factory). DiceServer/Program.cs es el ejemplo canonico. |
| DOC-03 | docs/usage.md cubre el flujo completo: que es la libreria, como integrarla, como verificar que funciona | McpAuthOptions tiene 7 propiedades publicas con XML docs. e2e-validate.sh contiene todos los comandos curl necesarios para la seccion de verificacion. Arquitectura: DcrHostedService + McpAuthorizationFilter + JWT Bearer pipeline. |
| KC-01 | scripts/keycloak-create-realm.sh crea un realm desde cero con DCR anonimo habilitado (elimina Trusted Hosts policy) | Keycloak Admin API: POST /admin/realms crea realm, GET+DELETE /admin/realms/{realm}/components para Trusted Hosts. Patron idempotente ya implementado en keycloak-setup-dice-scope.sh. |
| KC-02 | El script es idempotente: si el realm ya existe, verifica su configuracion sin fallar | Patron establecido: check con jq select -> create/update. El script existente usa exactamente este patron para scopes y mappers. Extender con GET /admin/realms/{realm} para verificar existencia del realm. |
| PKG-03 | Script scripts/publish-nuget.sh empaqueta y publica al feed de GitHub Packages | GitHub Packages: dotnet nuget push con --api-key PAT --source "github". Feed URL: https://nuget.pkg.github.com/OWNER/index.json. PAT necesita scope write:packages. |
| PKG-04 | Un nuevo proyecto puede instalar el package con dotnet add package McpAuth --source github | El consumidor necesita: dotnet nuget add source con username+PAT. PackageId es Aretaslab.McpAuth (no McpAuth). El comando correcto seria: dotnet add package Aretaslab.McpAuth --source github. |
</phase_requirements>

## Standard Stack

No se requieren nuevas dependencias para esta fase. Todo el trabajo es documentacion y scripts bash.

### Core (ya instalado)
| Tool | Version | Purpose | Why Standard |
|------|---------|---------|--------------|
| bash | 5.x | Shell scripts | Todos los scripts existentes usan bash con `set -euo pipefail` |
| curl | 7.x+ | HTTP calls en scripts Keycloak | Ya usado en keycloak-setup-dice-scope.sh y e2e-validate.sh |
| jq | 1.6+ | JSON parsing en scripts | Ya usado en todos los scripts existentes |
| sed | GNU | Version bump en csproj | Necesario para parsear/modificar el tag `<Version>` en XML |
| dotnet CLI | 9.0 | Build, test, pack, push | Ya configurado en el proyecto |

### Alternatives Considered
| Instead of | Could Use | Tradeoff |
|------------|-----------|----------|
| sed para version bump | dotnet-version-cli (global tool) | Anade dependencia externa. sed es suficiente para incrementar patch en `<Version>X.Y.Z</Version>` |
| .env file | Argumentos CLI | D-14 lo descarta explicitamente — credenciales en .env |
| Script bash para publish | dotnet tool / GitHub Actions | GitHub Actions es v2 backlog (deferred). Script manual es el scope de v1.1 |

## Architecture Patterns

### Estructura de entregables
```
/
├── README.md                              # Quickstart end-to-end (DOC-02)
├── docs/
│   └── usage.md                           # Guia avanzada (DOC-03)
├── scripts/
│   ├── keycloak-create-realm.sh           # Provisioning idempotente (KC-01, KC-02)
│   ├── keycloak-setup-dice-scope.sh       # (existente, sera absorbido por create-realm)
│   ├── e2e-validate.sh                    # (existente, referencia para docs)
│   └── publish-nuget.sh                   # Empaquetado y publicacion (PKG-03)
├── .env.example                           # Template de credenciales (nuevo)
└── .gitignore                             # Anadir .env a gitignore
```

### Pattern 1: Script Idempotente Keycloak (patron existente)
**What:** Cada recurso se verifica antes de crear/modificar. No "skip si existe" — se verifica el estado deseado.
**When to use:** Todos los recursos Keycloak: realm, Trusted Hosts policy, client scope, audience mapper, default scope assignment.
**Example (del script existente keycloak-setup-dice-scope.sh):**
```bash
# Check -> Create/Update pattern
EXISTING=$(curl -sf -H "Authorization: Bearer $ADMIN_TOKEN" \
  "$KC_URL/admin/realms/$KC_REALM/client-scopes" \
  | jq -r '.[] | select(.name=="dice:roll") | .id')

if [ -n "$EXISTING" ]; then
  SCOPE_ID="$EXISTING"
  # Verify state matches desired (D-11: re-verify, don't just skip)
else
  # Create resource
  curl -sf -X POST ...
fi
```

### Pattern 2: Keycloak Admin API Authentication
**What:** Obtener admin token del realm master, usar como Bearer token para todas las operaciones.
**Example (del script existente):**
```bash
ADMIN_TOKEN=$(curl -sf -X POST "$KC_URL/realms/master/protocol/openid-connect/token" \
  -d "client_id=admin-cli&username=$KC_ADMIN_USER&password=$KC_ADMIN_PASSWORD&grant_type=password" \
  | jq -r '.access_token')
```

### Pattern 3: Version Bump con sed
**What:** Incrementar patch version en el csproj usando sed.
**Example:**
```bash
CSPROJ="src/McpAuth/McpAuth.csproj"
# Extract current version
CURRENT=$(grep -oP '<Version>\K[^<]+' "$CSPROJ")
# Split into parts
IFS='.' read -r MAJOR MINOR PATCH <<< "$CURRENT"
# Increment patch
NEW_VERSION="$MAJOR.$MINOR.$((PATCH + 1))"
# Replace in file
sed -i "s|<Version>$CURRENT</Version>|<Version>$NEW_VERSION</Version>|" "$CSPROJ"
```

### Pattern 4: Pipeline de publicacion con early exit
**What:** Cadena de comandos donde cada paso debe pasar antes del siguiente.
**Example:**
```bash
set -euo pipefail  # El -e ya garantiza early exit en cualquier fallo

# 1. Bump version
bump_version
# 2. Build
dotnet build src/McpAuth -c Release
# 3. Test
dotnet test tests/McpAuth.Tests -c Release --no-build
# 4. Pack
dotnet pack src/McpAuth -c Release --no-build -o ./artifacts
# 5. Push
dotnet nuget push ./artifacts/*.nupkg --api-key "$GITHUB_TOKEN" --source "github"
```

### Anti-Patterns to Avoid
- **Hardcodear valores del DiceServer en keycloak-create-realm.sh:** El script debe ser generico (parametrizado via env vars). Los valores del DiceServer son solo defaults o ejemplo.
- **Documentar opciones sin mencionar defaults:** Cada opcion en usage.md debe mostrar su tipo, default y efecto.
- **Publicar sin tests:** D-15 exige dotnet test antes de dotnet pack — nunca saltar este paso.

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| JSON parsing en bash | Regex/awk sobre JSON | `jq` | JSON es fragil con regex; jq maneja edge cases |
| Version parsing | Custom string manipulation | `IFS='.' read -r` + arithmetic | Pattern establecido, robusto para semver simple |
| NuGet feed auth | Manual HTTP calls | `dotnet nuget add source` + `dotnet nuget push` | CLI maneja protocolos NuGet v3, retry, etc. |
| Keycloak admin auth | curl manual a cada endpoint | Pattern admin-token-from-master | Ya probado en 2 scripts existentes |

## Common Pitfalls

### Pitfall 1: PackageId vs nombre de instalacion
**What goes wrong:** El usuario escribe `dotnet add package McpAuth` pero el PackageId real es `Aretaslab.McpAuth`.
**Why it happens:** El nombre del proyecto (.csproj) no coincide con el PackageId configurado en Phase 05.
**How to avoid:** README y usage.md DEBEN usar `Aretaslab.McpAuth` en todos los comandos de instalacion. El requirement PKG-04 dice "McpAuth" pero el csproj tiene `Aretaslab.McpAuth`.
**Warning signs:** `dotnet add package McpAuth` falla con "not found".

### Pitfall 2: Trusted Hosts policy bloquea DCR anonimo
**What goes wrong:** DCR falla con 403 despues de crear el realm.
**Why it happens:** Keycloak crea la politica "Trusted Hosts" por defecto en cada realm nuevo, bloqueando DCR anonimo.
**How to avoid:** El script DEBE eliminar esta politica inmediatamente despues de crear el realm. Ya documentado en CLAUDE.md.
**Warning signs:** `curl -X POST $DCR_ENDPOINT` retorna 403 Forbidden.

### Pitfall 3: Admin token expira durante script largo
**What goes wrong:** Operaciones al final del script fallan con 401.
**Why it happens:** El admin token de Keycloak tiene TTL corto (default 60 segundos en master realm).
**How to avoid:** O bien refrescar el token antes de cada bloque de operaciones, o bien aceptar que el script es rapido (~5 segundos) y no necesita refresh. Documentar que si el script falla a mitad, re-ejecutar (idempotente).
**Warning signs:** HTTP 401 en operaciones que antes funcionaban.

### Pitfall 4: .env con credenciales commiteado accidentalmente
**What goes wrong:** GITHUB_TOKEN se sube al repo.
**Why it happens:** .env no esta en .gitignore (actualmente solo `deploy/keycloak/.env` esta ignorado, no `.env` en raiz).
**How to avoid:** Anadir `.env` a `.gitignore` en raiz. Crear `.env.example` sin valores reales.
**Warning signs:** `git status` muestra `.env` como untracked.

### Pitfall 5: GitHub Packages requiere PAT clasico
**What goes wrong:** Fine-grained PAT no funciona con NuGet push.
**Why it happens:** GitHub Packages NuGet registry solo acepta PAT clasico (classic) con scope `write:packages`.
**How to avoid:** Documentar explicitamente en README/usage.md que debe ser PAT clasico, no fine-grained.
**Warning signs:** 401 o 403 al hacer `dotnet nuget push`.

### Pitfall 6: dotnet nuget push sin source configurada
**What goes wrong:** El push falla porque no encuentra el source "github".
**Why it happens:** El source debe registrarse previamente con `dotnet nuget add source`.
**How to avoid:** El script publish-nuget.sh debe verificar/crear el source antes de push, o usar la URL directamente con `--source https://nuget.pkg.github.com/OWNER/index.json`.
**Warning signs:** "Unable to load the service index for source 'github'".

### Pitfall 7: Realm creation en master realm
**What goes wrong:** Se crean recursos en el realm master en vez de en un realm dedicado.
**Why it happens:** Confusion entre el endpoint de admin (que siempre usa master token) y el realm objetivo.
**How to avoid:** La estrategia de realm es "un realm por servidor MCP" (ver project_keycloak_infra.md). El script parametriza KC_REALM y opera sobre ese realm, autenticandose siempre contra master.
**Warning signs:** Scopes/clients aparecen en master en vez del realm dedicado.

## Code Examples

### API Surface completa de McpAuth (para documentar en README)

```csharp
// 1. Registrar servicios (extension method principal)
builder.Services.AddMcpOAuth2(options =>
{
    options.AuthServerUrl = "http://localhost:8080/realms/my-realm";
    options.Audience = "my-server";        // Opcional: si null, DCR lo obtiene
    options.ServerUrl = "http://localhost:3000";
    options.ScopesSupported = ["my:scope"];
});

// 2. Registrar MCP server con filtro de autorizacion
builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<MyTools>()
    .AddAuthorizationFilters()
    .WithRequestFilters(filters =>
    {
        filters.AddCallToolFilter(McpAuthorizationFilter.Create());
    });

// 3. Middleware pipeline
app.MapMcpOAuth2Metadata();  // UseAuthentication + UseAuthorization
app.MapMcp();

// 4. Decorar tools protegidos
[McpServerTool]
[McpAuthorize(Scopes = ["my:scope"])]
public static string ProtectedTool() => "secret";
```
Source: `src/DiceServer/Program.cs` y `src/DiceServer/DiceTools.cs`

### McpAuthOptions completas (para docs/usage.md)

| Propiedad | Tipo | Default | Descripcion |
|-----------|------|---------|-------------|
| AuthServerUrl | string | (requerido) | URL base del realm Keycloak |
| Audience | string? | null | Audience claim esperado. Si null, DCR lo obtiene automaticamente |
| ServerUrl | string? | null | URL del servidor MCP para Protected Resource Metadata |
| ClockSkew | TimeSpan | 1 minuto | Tolerancia para expiracion de tokens |
| JwksCacheInterval | TimeSpan? | null (24h default JWT Bearer) | Intervalo de refresh de JWKS |
| ScopesSupported | List\<string\> | ["mcp:tools"] | Scopes OAuth soportados |
| RequireHttpsMetadata | bool | false | Requerir HTTPS para metadata OIDC |

Source: `src/McpAuth/McpAuthOptions.cs`

### Keycloak Admin API — Crear realm
```bash
# POST /admin/realms — crear realm nuevo
curl -sf -X POST "$KC_URL/admin/realms" \
  -H "Authorization: Bearer $ADMIN_TOKEN" \
  -H "Content-Type: application/json" \
  -d "{
    \"realm\": \"$KC_REALM\",
    \"enabled\": true,
    \"registrationAllowed\": false
  }"
# Returns 201 Created on success, 409 if realm already exists
```

### Keycloak Admin API — Verificar realm existe
```bash
# GET /admin/realms/{realm} — returns 200 if exists, 404 if not
HTTP_CODE=$(curl -sf -o /dev/null -w "%{http_code}" \
  -H "Authorization: Bearer $ADMIN_TOKEN" \
  "$KC_URL/admin/realms/$KC_REALM")
```

### Keycloak Admin API — Eliminar Trusted Hosts policy
```bash
# Listar policies de tipo ClientRegistrationPolicy
POLICY_ID=$(curl -sf -H "Authorization: Bearer $ADMIN_TOKEN" \
  "$KC_URL/admin/realms/$KC_REALM/components?type=org.keycloak.services.clientregistration.policy.ClientRegistrationPolicy" \
  | jq -r '.[] | select(.name=="Trusted Hosts" and .subType=="anonymous") | .id')

if [ -n "$POLICY_ID" ]; then
  curl -sf -X DELETE -H "Authorization: Bearer $ADMIN_TOKEN" \
    "$KC_URL/admin/realms/$KC_REALM/components/$POLICY_ID"
fi
```
Source: CLAUDE.md seccion Keycloak constraints

### GitHub Packages — Push command
```bash
dotnet nuget push "./artifacts/Aretaslab.McpAuth.$VERSION.nupkg" \
  --api-key "$GITHUB_TOKEN" \
  --source "https://nuget.pkg.github.com/$GITHUB_OWNER/index.json"
```

### GitHub Packages — Consumer installs
```bash
# Anadir feed (una vez)
dotnet nuget add source "https://nuget.pkg.github.com/OWNER/index.json" \
  --name github --username OWNER --password TOKEN \
  --store-password-in-clear-text

# Instalar package
dotnet add package Aretaslab.McpAuth --source github
```
Source: [GitHub Packages NuGet docs](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry)

## Discretion Recommendations

### Errores para troubleshooting (D-08)
Basado en el codigo, spikes y el historial del proyecto, los errores mas comunes son:

1. **"McpAuthOptions.AuthServerUrl is required"** — se olvido configurar AuthServerUrl en AddMcpOAuth2
2. **"McpAuthOptions.Audience is required for token validation. DCR may have failed to set it."** — DCR fallo (Keycloak no accesible, Trusted Hosts activa)
3. **401 en tool protegido** — token expirado, audience incorrecto, o Keycloak no tiene el scope configurado
4. **403 en DCR endpoint** — Trusted Hosts policy no eliminada (gotcha critico documentado en CLAUDE.md)
5. **"Authentication required. Provide a valid Bearer token."** — respuesta del McpAuthorizationFilter cuando no hay token
6. **"Insufficient scope. Missing: X"** — token no tiene los scopes requeridos por [McpAuthorize]
7. **OIDC discovery falla** — AuthServerUrl incorrecto o Keycloak no accesible

### .env.example format
```
# GitHub Packages credentials for publish-nuget.sh
GITHUB_TOKEN=ghp_xxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxxx
GITHUB_OWNER=aretaslab
```

### Commit de version bump
**Recomendacion:** El script de publicacion NO debe crear un commit automatico. Solo modifica el csproj. El desarrollador decide si commitear antes o despues de publicar. Razon: mantener el script simple y predecible; el commit es una decision del workflow del equipo, no del script.

### Orden de secciones README
1. Titulo y descripcion (1 parrafo)
2. Quickstart (Keycloak setup -> instalar package -> configurar -> decorar tools -> ejecutar -> verificar)
3. Referencia al DiceServer como ejemplo completo
4. Link a docs/usage.md para opciones avanzadas
5. Licencia

### Orden de secciones docs/usage.md
1. Que es McpAuth (1 parrafo)
2. Integracion paso a paso (mas detallada que README)
3. Opciones avanzadas (McpAuthOptions completas)
4. Arquitectura interna (DCR, filtro, JWT Bearer)
5. Verificacion E2E (comandos curl)
6. Configurar feed GitHub Packages (como consumidor)
7. Troubleshooting
8. Referencia API (links a XML docs)

## State of the Art

| Old Approach | Current Approach | When Changed | Impact |
|--------------|------------------|--------------|--------|
| nuget.config para auth | dotnet nuget add source --store-password-in-clear-text | dotnet 6+ | No necesita archivo nuget.config si se usa CLI |
| PAT fine-grained | PAT clasico (para NuGet) | N/A | GitHub Packages NuGet NO soporta fine-grained PATs |
| keycloak-setup-dice-scope.sh (dice-only) | keycloak-create-realm.sh (generico) | Esta fase | Script nuevo absorbe logica del existente, parametrizado |

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xunit 2.9.2 |
| Config file | tests/McpAuth.Tests/McpAuth.Tests.csproj |
| Quick run command | `dotnet test tests/McpAuth.Tests -c Release --no-build -x` |
| Full suite command | `dotnet test tests/McpAuth.Tests` |

### Phase Requirements -> Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| DOC-02 | README.md exists and contains quickstart sections | manual-only | N/A — review document content | N/A |
| DOC-03 | docs/usage.md exists and covers all sections | manual-only | N/A — review document content | N/A |
| KC-01 | keycloak-create-realm.sh creates realm with DCR | smoke | `bash scripts/keycloak-create-realm.sh` (requiere Keycloak corriendo) | Wave 0 (script no existe aun) |
| KC-02 | Script es idempotente (re-run no falla) | smoke | Run script twice, verify no errors | N/A — same script as KC-01 |
| PKG-03 | publish-nuget.sh builds, tests, packs, pushes | smoke | `bash scripts/publish-nuget.sh` (requiere .env con token) | Wave 0 (script no existe aun) |
| PKG-04 | Package instalable con dotnet add package | smoke | `dotnet add package Aretaslab.McpAuth --source github` (requiere feed configurado) | N/A — manual verification |

### Sampling Rate
- **Per task commit:** `dotnet build && dotnet test tests/McpAuth.Tests` (verificar que cambios no rompen nada)
- **Per wave merge:** Full test suite + shellcheck en scripts bash
- **Phase gate:** Scripts ejecutables sin error, documentacion completa, package instalable

### Wave 0 Gaps
- [ ] `.env` added to root `.gitignore` — prevents credential leak
- [ ] `shellcheck` validation of both new scripts (optional but recommended)

## Open Questions

1. **keycloak-setup-dice-scope.sh: eliminar o mantener?**
   - What we know: D-13 dice que keycloak-create-realm.sh "absorbe la logica" del script existente
   - What's unclear: Si el script viejo se elimina, se mantiene como wrapper, o se deja como esta
   - Recommendation: Mantener el viejo como referencia y marcar con comentario que keycloak-create-realm.sh es el reemplazo. No eliminar para no romper workflows existentes.

2. **PackageReadmeFile en csproj**
   - What we know: Deferred item, pero se menciona como "puede anadirse opcionalmente si trivial"
   - What's unclear: Si el planner lo incluye como task adicional
   - Recommendation: Incluir como tarea trivial (1 linea en csproj + include file en ItemGroup). Mejora la experiencia en GitHub Packages browser.

## Sources

### Primary (HIGH confidence)
- `src/McpAuth/McpAuthOptions.cs` — API surface completa, 7 propiedades con XML docs
- `src/DiceServer/Program.cs` — Ejemplo canonico de integracion
- `src/McpAuth/DependencyInjection/McpOAuth2ServiceCollectionExtensions.cs` — Extension methods publicos
- `src/McpAuth/Authorization/McpAuthorizeAttribute.cs` — Atributo de autorizacion
- `src/McpAuth/Authorization/McpAuthorizationFilter.cs` — Filtro de autorizacion con mensajes de error
- `scripts/keycloak-setup-dice-scope.sh` — Patron idempotente establecido
- `scripts/e2e-validate.sh` — Comandos curl de referencia
- `src/McpAuth/McpAuth.csproj` — Package metadata (PackageId=Aretaslab.McpAuth, Version=1.1.0)
- `CLAUDE.md` — Keycloak endpoints, Trusted Hosts setup
- [GitHub Packages NuGet registry docs](https://docs.github.com/en/packages/working-with-a-github-packages-registry/working-with-the-nuget-registry) — Push commands, auth requirements, feed URL format

### Secondary (MEDIUM confidence)
- [Keycloak Admin REST API docs](https://www.keycloak.org/docs-api/latest/rest-api/index.html) — Realm creation endpoint
- [Bash csproj version bump patterns](https://gist.github.com/garethstephenson/cf76e71e48c2335ad22b918d7e8f5d3d) — sed pattern for Version tag

### Tertiary (LOW confidence)
- None

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH — no new dependencies, all tools already in use in the project
- Architecture: HIGH — all patterns established in existing scripts and codebase
- Pitfalls: HIGH — identified from actual code, documented gotchas in CLAUDE.md, and GitHub Packages docs
- Documentation content: HIGH — API surface is small and fully visible in source

**Research date:** 2026-03-23
**Valid until:** 2026-04-23 (stable — documentation phase, no fast-moving dependencies)
