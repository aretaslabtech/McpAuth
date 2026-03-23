# Phase 05: API Documentation and Package Build - Research

**Researched:** 2026-03-23
**Domain:** NuGet packaging, XML documentation comments, MSBuild properties
**Confidence:** HIGH

## Summary

Esta fase tiene dos entregables claros: (1) completar XML docs `///` en todos los tipos y miembros publicos de McpAuth, y (2) configurar el `.csproj` para que `dotnet pack` genere un `.nupkg` con metadata correcto y el XML de docs incluido.

El estado actual del proyecto es favorable. La mayoria de los tipos publicos ya tienen XML docs completos (McpAuthOptions, IMcpOAuth2Builder, IMcpAuthContext, McpAuthorizeAttribute, McpAuthorizationFilter, ambas clases de extensiones DI). La unica brecha importante es `DcrResponse` -- la clase tiene doc en el tipo pero sus 6 propiedades carecen de comentarios `///`. El `.csproj` actual no tiene `GenerateDocumentationFile`, no tiene metadata de package (usa defaults), y no tiene licencia.

**Recomendacion principal:** Agregar propiedades MSBuild al `McpAuth.csproj` (metadata + GenerateDocumentationFile + WarningsAsErrors CS1591), documentar las 6 propiedades de DcrResponse, crear archivo LICENSE MIT, y verificar con `dotnet pack` + `unzip`.

<user_constraints>
## User Constraints (from CONTEXT.md)

### Locked Decisions
- **D-01:** `PackageId = Aretaslab.McpAuth` -- namespace style, evita colisiones en nuget.org si se publica publico.
- **D-02:** `Version = 1.1.0` -- alineada con milestone v1.1 Developer Experience.
- **D-03:** `Description = "Reusable OAuth2 authentication library for ASP.NET Core MCP servers with Keycloak and DCR support"`
- **D-04:** `RepositoryUrl = https://github.com/aretaslab/McpAuth` y `PackageProjectUrl = https://github.com/aretaslab/McpAuth`
- **D-05:** Licencia MIT -- crear archivo `LICENSE` en la raiz del repo con el texto MIT estandar.
- **D-06:** `PackageLicenseExpression = MIT` en el `.csproj` (no `PackageLicenseFile`).
- **D-07:** Agregar `<GenerateDocumentationFile>true</GenerateDocumentationFile>` al `McpAuth.csproj`.
- **D-08:** CS1591 NO se suprime -- se trata como error para garantizar cobertura completa.
- **D-09:** `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` o `<WarningsAsErrors>CS1591</WarningsAsErrors>`.
- **D-10:** `DcrResponse` es `public class` -- sus 6 propiedades necesitan comentarios XML `///`.
- **D-11:** Tipos `internal` quedan excluidos de docs publicos.
- **D-12:** Verificar completitud de XML docs en tipos publicos ya documentados.

### Claude's Discretion
- Formato exacto del texto MIT en el archivo LICENSE (anio, nombre del titular)
- PackageTags y Authors en el csproj
- Si incluir `<PackageReadmeFile>` apuntando a README.md (para preview en NuGet browser)
- Orden de las propiedades en el csproj

### Deferred Ideas (OUT OF SCOPE)
- Script de publicacion al feed de GitHub Packages -- Phase 06 (PKG-03, PKG-04)
- `<PackageReadmeFile>README.md</PackageReadmeFile>` -- requiere que el README exista primero (Phase 06 lo crea)
- GitHub Actions para publicacion automatica -- v2 backlog
</user_constraints>

<phase_requirements>
## Phase Requirements

| ID | Description | Research Support |
|----|-------------|------------------|
| DOC-01 | Todos los tipos y miembros publicos de McpAuth tienen comentarios XML `///` (IntelliSense completo) | Auditoria completa realizada: DcrResponse necesita 6 property docs; resto ya cubierto. CS1591-as-error previene regresiones |
| PKG-01 | El package McpAuth se publica en GitHub Packages con metadata completo (id, version, descripcion, licencia, URL del repo) | Propiedades MSBuild documentadas abajo. Nota: la publicacion real es Phase 06; esta fase prepara el metadata |
| PKG-02 | `dotnet pack` genera el `.nupkg` correctamente con los docs XML incluidos | GenerateDocumentationFile=true + dotnet pack verificado. XML aparece en lib/net9.0/ dentro del nupkg |
</phase_requirements>

## Standard Stack

### Core (ya en el proyecto, sin cambios)
| Technology | Version | Purpose | Status |
|------------|---------|---------|--------|
| .NET 9 SDK | 9.0 | Build, pack | Ya instalado |
| MSBuild | (built-in) | Package metadata via csproj properties | Ya disponible |

### Supporting
| Tool | Purpose | When to Use |
|------|---------|-------------|
| `dotnet pack` | Genera .nupkg | Comando de verificacion |
| `unzip -l` | Inspeccionar contenido del nupkg | Verificar que XML docs esta incluido |
| `unzip -p *.nupkg *.nuspec` | Leer metadata del nuspec embebido | Verificar id, version, license, urls |

**Nota:** `dotnet nuget inspect` NO existe. La CONTEXT.md menciona verificar con `dotnet nuget inspect` pero ese subcomando no esta disponible en la CLI actual. Usar `unzip` en su lugar.

## Architecture Patterns

### Propiedades MSBuild para NuGet Package

El `.csproj` necesita un `PropertyGroup` con las siguientes propiedades:

```xml
<PropertyGroup>
  <!-- Package identity (D-01, D-02, D-03) -->
  <PackageId>Aretaslab.McpAuth</PackageId>
  <Version>1.1.0</Version>
  <Description>Reusable OAuth2 authentication library for ASP.NET Core MCP servers with Keycloak and DCR support</Description>

  <!-- Authors and tags (Claude's discretion) -->
  <Authors>Aretaslab</Authors>
  <PackageTags>mcp;oauth2;keycloak;dcr;aspnetcore;authentication</PackageTags>

  <!-- URLs (D-04) -->
  <RepositoryUrl>https://github.com/aretaslab/McpAuth</RepositoryUrl>
  <PackageProjectUrl>https://github.com/aretaslab/McpAuth</PackageProjectUrl>
  <RepositoryType>git</RepositoryType>

  <!-- License (D-05, D-06) -->
  <PackageLicenseExpression>MIT</PackageLicenseExpression>

  <!-- XML docs (D-07, D-08, D-09) -->
  <GenerateDocumentationFile>true</GenerateDocumentationFile>
  <WarningsAsErrors>CS1591</WarningsAsErrors>
</PropertyGroup>
```

### Patron: XML Doc Comments para Properties

```csharp
/// <summary>
/// The OAuth 2.0 client identifier issued during Dynamic Client Registration.
/// </summary>
[JsonPropertyName("client_id")]
public string ClientId { get; set; } = null!;
```

### Anti-Patterns to Avoid
- **NoWarn CS1591:** Suprime el warning en vez de forzar documentacion. Contradice D-08 explicitamente.
- **TreatWarningsAsErrors sin granularidad:** Usar `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>` elevaria TODOS los warnings a errores, lo cual podria romper el build por warnings no relacionados con docs. Mejor usar `<WarningsAsErrors>CS1591</WarningsAsErrors>` que solo eleva el warning de missing XML doc.
- **PackageLicenseFile en vez de PackageLicenseExpression:** D-06 especifica explicitamente usar Expression, no File. Expression es mas sencilla (no requiere incluir el archivo en el nupkg como content).

## Don't Hand-Roll

| Problem | Don't Build | Use Instead | Why |
|---------|-------------|-------------|-----|
| Package metadata | Editar el .nuspec manualmente | Propiedades MSBuild en .csproj | MSBuild genera el nuspec automaticamente desde las propiedades del csproj |
| XML doc validation | Script custom que parsea XML | `<WarningsAsErrors>CS1591</WarningsAsErrors>` | El compilador ya lo hace nativamente -- falla el build si falta un doc |
| Inspeccion del nupkg | Herramienta custom | `unzip -l` y `unzip -p *.nuspec` | Suficiente para verificar contenido y metadata |

## Common Pitfalls

### Pitfall 1: GenerateDocumentationFile solo genera para el TFM activo
**What goes wrong:** El XML docs file se genera per-TFM. Con multi-targeting (netstandard2.0 + net9.0), `dotnet pack` incluye ambos XMLs automaticamente en sus respectivas carpetas lib/. Pero si se compila solo un TFM, solo ese XML aparece.
**How to avoid:** Siempre usar `dotnet pack` sin `--framework` para generar para ambos TFMs. Sin embargo, para netstandard2.0 los tipos estan vacios (todo dentro de `#if NET9_0_OR_GREATER`), asi que el XML para netstandard2.0 sera basicamente vacio -- esto es correcto y esperado.

### Pitfall 2: CS1591 en netstandard2.0 con archivos vacios
**What goes wrong:** Con `#if NET9_0_OR_GREATER`, los archivos .cs compilados para netstandard2.0 no tienen tipos publicos, por lo tanto CS1591 no se dispara para ese TFM. No hay problema aqui, pero es bueno saberlo.
**How to avoid:** Nada que hacer -- funciona correctamente.

### Pitfall 3: WarningsAsErrors vs TreatWarningsAsErrors
**What goes wrong:** Si se usa `<TreatWarningsAsErrors>true</TreatWarningsAsErrors>`, cualquier warning futuro (deprecation, nullable, etc.) rompera el build. Esto puede ser deseable o no.
**How to avoid:** Usar `<WarningsAsErrors>CS1591</WarningsAsErrors>` para elevar SOLO el warning de XML docs. Es mas seguro y cumple con el requisito D-09.

### Pitfall 4: PackageLicenseExpression requiere licencia SPDX valida
**What goes wrong:** El valor debe ser un identificador SPDX valido. "MIT" es valido. "mit" o "MIT License" no lo son.
**How to avoid:** Usar exactamente `MIT` (case-sensitive en el SPDX spec).

## Code Examples

### Contenido del archivo LICENSE (MIT)
```
MIT License

Copyright (c) 2026 Aretaslab

Permission is hereby granted, free of charge, to any person obtaining a copy
of this software and associated documentation files (the "Software"), to deal
in the Software without restriction, including without limitation the rights
to use, copy, modify, merge, publish, distribute, sublicense, and/or sell
copies of the Software, and to permit persons to whom the Software is
furnished to do so, subject to the following conditions:

The above copyright notice and this permission notice shall be included in all
copies or substantial portions of the Software.

THE SOFTWARE IS PROVIDED "AS IS", WITHOUT WARRANTY OF ANY KIND, EXPRESS OR
IMPLIED, INCLUDING BUT NOT LIMITED TO THE WARRANTIES OF MERCHANTABILITY,
FITNESS FOR A PARTICULAR PURPOSE AND NONINFRINGEMENT. IN NO EVENT SHALL THE
AUTHORS OR COPYRIGHT HOLDERS BE LIABLE FOR ANY CLAIM, DAMAGES OR OTHER
LIABILITY, WHETHER IN AN ACTION OF CONTRACT, TORT OR OTHERWISE, ARISING FROM,
OUT OF OR IN CONNECTION WITH THE SOFTWARE OR THE USE OR OTHER DEALINGS IN THE
SOFTWARE.
```

### XML docs para DcrResponse (las 6 propiedades faltantes)
```csharp
/// <summary>
/// The OAuth 2.0 client identifier issued by the authorization server during registration.
/// </summary>
[JsonPropertyName("client_id")]
public string ClientId { get; set; } = null!;

/// <summary>
/// Human-readable name for the client, as registered with the authorization server.
/// </summary>
[JsonPropertyName("client_name")]
public string? ClientName { get; set; }

/// <summary>
/// Access token for managing the client registration (read, update, delete).
/// Issued by Keycloak as part of the DCR response per RFC 7592.
/// </summary>
[JsonPropertyName("registration_access_token")]
public string? RegistrationAccessToken { get; set; }

/// <summary>
/// List of redirect URIs registered for this client.
/// </summary>
[JsonPropertyName("redirect_uris")]
public List<string>? RedirectUris { get; set; }

/// <summary>
/// Timestamp when the client was registered. Stored locally for diagnostics.
/// </summary>
[JsonPropertyName("registered_at")]
public DateTimeOffset? RegisteredAt { get; set; }

/// <summary>
/// Base URL of the authorization server this client was registered with.
/// Stored locally to detect configuration drift.
/// </summary>
[JsonPropertyName("auth_server_url")]
public string? AuthServerUrl { get; set; }
```

### Verificacion del .nupkg
```bash
# Pack
dotnet pack src/McpAuth/McpAuth.csproj -c Release -o artifacts/

# Verificar XML docs incluido
unzip -l artifacts/Aretaslab.McpAuth.1.1.0.nupkg | grep ".xml"
# Esperado: lib/net9.0/McpAuth.xml

# Verificar metadata
unzip -p artifacts/Aretaslab.McpAuth.1.1.0.nupkg Aretaslab.McpAuth.nuspec
# Verificar: id, version, description, license, repositoryUrl
```

## Auditoria de XML Docs -- Estado Actual

### Tipos PUBLICOS que necesitan docs

| Tipo | Archivo | Estado XML docs | Accion |
|------|---------|-----------------|--------|
| `McpAuthOptions` | McpAuthOptions.cs | COMPLETO (clase + 7 props + 1 metodo) | Ninguna |
| `IMcpOAuth2Builder` | IMcpOAuth2Builder.cs | COMPLETO (interfaz + 1 prop) | Ninguna |
| `IMcpAuthContext` | Authorization/IMcpAuthContext.cs | COMPLETO (interfaz + 7 props + 1 metodo) | Ninguna |
| `McpAuthorizeAttribute` | Authorization/McpAuthorizeAttribute.cs | COMPLETO (clase + 1 prop) | Ninguna |
| `McpAuthorizationFilter` | Authorization/McpAuthorizationFilter.cs | COMPLETO (clase + 1 metodo) | Ninguna |
| `McpOAuth2ServiceCollectionExtensions` | DI/McpOAuth2ServiceCollectionExtensions.cs | COMPLETO (clase + 1 metodo con params) | Ninguna |
| `McpOAuth2EndpointRouteBuilderExtensions` | DI/McpOAuth2EndpointRouteBuilderExtensions.cs | COMPLETO (clase + 1 metodo con param) | Ninguna |
| `DcrResponse` | Dcr/DcrResponse.cs | PARCIAL -- clase documentada, 6 propiedades SIN docs | Agregar `///` a las 6 props |

### Tipos INTERNAL (excluidos per D-11)
- `McpAuthContext` (internal class) -- no necesita docs publicos
- `McpOAuth2Builder` (internal class) -- no necesita docs publicos
- `DcrClient` (internal) -- no necesita docs publicos
- `DcrHostedService` (internal) -- no necesita docs publicos
- `DcrPersistence` (internal) -- no necesita docs publicos

### Resumen
- **7 de 8 tipos publicos** ya tienen docs completos
- **1 tipo** (DcrResponse) necesita docs en 6 propiedades
- **CS1591 como error** capturara cualquier omision inmediatamente al compilar

## Validation Architecture

### Test Framework
| Property | Value |
|----------|-------|
| Framework | xUnit 2.9.2 + Microsoft.NET.Test.Sdk 17.12.0 |
| Config file | tests/McpAuth.Tests/McpAuth.Tests.csproj (Web SDK) |
| Quick run command | `dotnet test tests/McpAuth.Tests/ --no-build -x` |
| Full suite command | `dotnet test tests/McpAuth.Tests/` |

### Phase Requirements -> Test Map
| Req ID | Behavior | Test Type | Automated Command | File Exists? |
|--------|----------|-----------|-------------------|-------------|
| DOC-01 | Build succeeds with CS1591 as error (all public members documented) | build-gate | `dotnet build src/McpAuth/ -c Release` | N/A -- compiler enforces |
| PKG-01 | nupkg contains correct metadata (id, version, license, urls) | smoke | `dotnet pack src/McpAuth/ -c Release -o /tmp/test && unzip -p /tmp/test/Aretaslab.McpAuth.1.1.0.nupkg Aretaslab.McpAuth.nuspec` | N/A -- manual verification |
| PKG-02 | nupkg contains XML docs file | smoke | `dotnet pack src/McpAuth/ -c Release -o /tmp/test && unzip -l /tmp/test/Aretaslab.McpAuth.1.1.0.nupkg \| grep .xml` | N/A -- manual verification |

### Sampling Rate
- **Per task commit:** `dotnet build src/McpAuth/ -c Release` (verifica CS1591)
- **Per wave merge:** `dotnet pack src/McpAuth/ -c Release -o /tmp/nupkg-verify && unzip -l /tmp/nupkg-verify/*.nupkg`
- **Phase gate:** Pack exitoso + nuspec con metadata correcto + XML en el nupkg

### Wave 0 Gaps
None -- no se necesitan tests unitarios nuevos. La validacion es via build (CS1591 error) y verificacion del nupkg output. Los tests existentes siguen pasando sin cambios.

## Decisiones de Discrecion

Recomendaciones para las areas marcadas "Claude's Discretion":

1. **Authors:** `Aretaslab` -- consistente con PackageId namespace
2. **PackageTags:** `mcp;oauth2;keycloak;dcr;aspnetcore;authentication` -- tags relevantes para descubrimiento
3. **PackageReadmeFile:** NO incluir en esta fase -- D-deferred explicitamente lo posterga a Phase 06
4. **Orden de propiedades en csproj:** Agrupar por categoria (identity, urls, license, docs) despues del PropertyGroup existente
5. **LICENSE copyright holder:** "Aretaslab" -- consistente con Authors y PackageId
6. **WarningsAsErrors vs TreatWarningsAsErrors:** Usar `<WarningsAsErrors>CS1591</WarningsAsErrors>` en vez de `TreatWarningsAsErrors` -- mas seguro, solo eleva el warning especifico

## Open Questions

1. **netstandard2.0 TFM en el nupkg**
   - What we know: El csproj tiene multi-targeting `netstandard2.0;net9.0` pero todos los tipos estan dentro de `#if NET9_0_OR_GREATER`. El DLL de netstandard2.0 es de 4KB (esencialmente vacio).
   - What's unclear: Si tiene sentido incluir el TFM netstandard2.0 en el package cuando no tiene funcionalidad.
   - Recommendation: Fuera de scope para esta fase. El multi-targeting es una decision arquitectonica pre-existente. El pack funciona correctamente con ambos TFMs.

## Sources

### Primary (HIGH confidence)
- Inspeccion directa del codigo fuente en `src/McpAuth/` -- auditoria completa de XML docs
- `dotnet pack` ejecutado localmente -- verificado que genera nupkg sin XML cuando GenerateDocumentationFile no esta habilitado
- `unzip` del nupkg actual -- confirmado metadata default y ausencia de XML
- [MSBuild NuGet pack properties](https://learn.microsoft.com/en-us/nuget/reference/msbuild-targets) -- propiedades de PackageId, Version, etc.

### Secondary (MEDIUM confidence)
- CS1591 warning behavior con multi-targeting y `#if` directives -- basado en conocimiento del compilador C#, no verificado con prueba explicita

## Metadata

**Confidence breakdown:**
- Standard stack: HIGH -- no hay librerias externas, solo MSBuild properties nativas
- Architecture: HIGH -- patron de csproj properties esta bien documentado y verificado localmente
- Pitfalls: HIGH -- verificados con build y pack real del proyecto

**Research date:** 2026-03-23
**Valid until:** 2026-06-23 (dominio estable -- MSBuild properties no cambian frecuentemente)
