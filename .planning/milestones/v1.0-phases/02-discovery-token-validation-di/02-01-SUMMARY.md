---
phase: 02-discovery-token-validation-di
plan: 01
subsystem: auth
tags: [jwt, keycloak, aspnetcore, di, token-validation, mcp-oauth2]

# Dependency graph
requires:
  - phase: 01-foundation-and-dcr-spike
    provides: McpAuth.csproj multi-target library with ModelContextProtocol.AspNetCore reference
provides:
  - McpAuthOptions configuration POCO with validation
  - IMcpOAuth2Builder fluent builder interface
  - AddMcpOAuth2() single-call DI extension method
  - JWT Bearer authentication with OIDC auto-discovery
  - Custom AudienceValidator rejecting tokens without aud claim
  - MCP challenge scheme for WWW-Authenticate headers
affects: [02-02, phase-03]

# Tech tracking
tech-stack:
  added: [Microsoft.AspNetCore.Authentication.JwtBearer 9.0.0, Microsoft.AspNetCore.Mvc.Testing 9.0.0]
  patterns: [options-validate-pattern, fluent-builder-di, custom-audience-validator]

key-files:
  created:
    - src/McpAuth/McpAuthOptions.cs
    - src/McpAuth/IMcpOAuth2Builder.cs
    - src/McpAuth/DependencyInjection/McpOAuth2Builder.cs
    - src/McpAuth/DependencyInjection/McpOAuth2ServiceCollectionExtensions.cs
    - tests/McpAuth.Tests/DiRegistrationTests.cs
    - tests/McpAuth.Tests/TokenValidationParametersTests.cs
  modified:
    - src/McpAuth/McpAuth.csproj
    - tests/McpAuth.Tests/McpAuth.Tests.csproj

key-decisions:
  - "ProtectedResourceMetadata uses string properties (not Uri) matching MCP SDK 1.1.0 types"
  - "Test project uses Microsoft.NET.Sdk.Web to access ASP.NET Core shared framework types"

patterns-established:
  - "Options-Validate pattern: McpAuthOptions.Validate() throws InvalidOperationException with descriptive message"
  - "Fluent builder DI: AddMcpOAuth2() returns IMcpOAuth2Builder for future chaining"
  - "TDD workflow: RED (failing tests) then GREEN (implementation) with atomic commits per phase"
  - "#if NET9_0_OR_GREATER guards on all ASP.NET Core dependent code"

requirements-completed: [DI-01, DI-02, TOKEN-01, TOKEN-02, TOKEN-03, TOKEN-04, DISC-03]

# Metrics
duration: 6min
completed: 2026-03-21
---

# Phase 02 Plan 01: DI Surface and Token Validation Summary

**AddMcpOAuth2() extension wrapping JWT Bearer + MCP challenge scheme + authorization with strict audience validation and 1-minute ClockSkew default**

## Performance

- **Duration:** 6 min
- **Started:** 2026-03-21T20:31:55Z
- **Completed:** 2026-03-21T20:37:55Z
- **Tasks:** 2
- **Files modified:** 8

## Accomplishments
- McpAuthOptions POCO with Validate() enforcing AuthServerUrl and Audience as required fields
- AddMcpOAuth2() single DI call configuring JWT Bearer (Authority = AuthServerUrl for OIDC discovery), MCP challenge scheme, and authorization
- Custom AudienceValidator that explicitly rejects tokens without aud claim, with case-insensitive and trailing-slash-trimmed matching
- ClockSkew defaulting to 1 minute (overriding .NET's 5-minute default), with D-13 warning log on margin-accepted tokens
- 13 unit tests covering DI registration (6) and token validation parameters (7)

## Task Commits

Each task was committed atomically:

1. **Task 1: Create McpAuthOptions, IMcpOAuth2Builder, McpOAuth2Builder, and test scaffolds** - `a562e08` (test)
2. **Task 2: Implement AddMcpOAuth2() extension method** - `f13fdfc` (feat)

## Files Created/Modified
- `src/McpAuth/McpAuthOptions.cs` - Configuration POCO with AuthServerUrl, Audience, ClockSkew, JwksCacheInterval, ScopesSupported, RequireHttpsMetadata, Validate()
- `src/McpAuth/IMcpOAuth2Builder.cs` - Fluent builder interface with IServiceCollection Services property
- `src/McpAuth/DependencyInjection/McpOAuth2Builder.cs` - Internal builder implementation
- `src/McpAuth/DependencyInjection/McpOAuth2ServiceCollectionExtensions.cs` - AddMcpOAuth2() extension method
- `src/McpAuth/McpAuth.csproj` - Added FrameworkReference for ASP.NET Core and JwtBearer package
- `tests/McpAuth.Tests/McpAuth.Tests.csproj` - Added JwtBearer, Mvc.Testing, DiceServer reference; switched to SDK.Web
- `tests/McpAuth.Tests/DiRegistrationTests.cs` - 6 tests for DI registration behavior
- `tests/McpAuth.Tests/TokenValidationParametersTests.cs` - 7 tests for token validation parameters

## Decisions Made
- ProtectedResourceMetadata properties (Resource, AuthorizationServers) are strings in MCP SDK 1.1.0, not Uri -- adjusted from RESEARCH.md pattern which assumed Uri
- Test project changed to Microsoft.NET.Sdk.Web to access JwtBearerOptions and IdentityModel.Tokens types
- JwtBearer NuGet package explicitly added to McpAuth.csproj (not included in FrameworkReference)

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Added JwtBearer NuGet package to McpAuth.csproj**
- **Found during:** Task 2 (AddMcpOAuth2 implementation)
- **Issue:** FrameworkReference Microsoft.AspNetCore.App does not include JwtBearer types; build failed with CS0234
- **Fix:** Added `<PackageReference Include="Microsoft.AspNetCore.Authentication.JwtBearer" Version="9.0.0" />` to net9.0 ItemGroup
- **Files modified:** src/McpAuth/McpAuth.csproj
- **Verification:** Build succeeds with 0 warnings, 0 errors
- **Committed in:** f13fdfc (Task 2 commit)

**2. [Rule 3 - Blocking] Changed test project SDK to Microsoft.NET.Sdk.Web**
- **Found during:** Task 1 (test scaffold creation)
- **Issue:** Test project needed ASP.NET Core shared framework types for JwtBearerOptions and IAuthenticationSchemeProvider
- **Fix:** Changed project SDK from Microsoft.NET.Sdk to Microsoft.NET.Sdk.Web
- **Files modified:** tests/McpAuth.Tests/McpAuth.Tests.csproj
- **Verification:** Tests compile and pass

**3. [Rule 3 - Blocking] Added JwtBearer package to test project**
- **Found during:** Task 1 (test scaffold creation)
- **Issue:** JwtBearerOptions/JwtBearerDefaults not available even with SDK.Web
- **Fix:** Added Microsoft.AspNetCore.Authentication.JwtBearer 9.0.0 package reference
- **Files modified:** tests/McpAuth.Tests/McpAuth.Tests.csproj
- **Verification:** Tests compile and pass

**4. [Rule 1 - Bug] Fixed ProtectedResourceMetadata property types**
- **Found during:** Task 2 (AddMcpOAuth2 implementation)
- **Issue:** RESEARCH.md pattern used `new Uri(...)` for Resource and AuthorizationServers, but MCP SDK 1.1.0 expects string properties
- **Fix:** Changed to plain string values: `Resource = options.ServerUrl ?? "http://localhost"`, `AuthorizationServers = { options.AuthServerUrl }`
- **Files modified:** src/McpAuth/DependencyInjection/McpOAuth2ServiceCollectionExtensions.cs
- **Verification:** Build succeeds, all 13 tests pass

---

**Total deviations:** 4 auto-fixed (1 bug, 3 blocking)
**Impact on plan:** All fixes necessary for compilation and correctness. No scope creep.

## Issues Encountered
None beyond the auto-fixed deviations above.

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- AddMcpOAuth2() is ready for Plan 02 to wire into DiceServer Program.cs
- MapMcpOAuth2Metadata() extension method still needed (Plan 02 scope)
- Integration tests with WebApplicationFactory can now use the registered auth services

---
*Phase: 02-discovery-token-validation-di*
*Completed: 2026-03-21*
