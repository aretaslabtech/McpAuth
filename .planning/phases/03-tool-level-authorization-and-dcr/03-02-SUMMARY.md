---
phase: 03-tool-level-authorization-and-dcr
plan: 02
subsystem: auth
tags: [dcr, rfc7591, keycloak, hosted-service, json-persistence]

# Dependency graph
requires:
  - phase: 02-discovery-token-validation-di
    provides: McpAuthOptions with AuthServerUrl and Audience fields, DI surface via AddMcpOAuth2
provides:
  - DcrClient for RFC 7591 registration against Keycloak
  - DcrPersistence for JSON file-based client_id storage
  - DcrHostedService for automatic DCR at startup
  - DcrResponse DTO for registration response deserialization
affects: [03-03-PLAN, 04-demo-server]

# Tech tracking
tech-stack:
  added: []
  patterns: [IHostedService for async startup operations, JSON file persistence for client state, OIDC discovery for endpoint resolution]

key-files:
  created:
    - src/McpAuth/Dcr/DcrResponse.cs
    - src/McpAuth/Dcr/DcrPersistence.cs
    - src/McpAuth/Dcr/DcrClient.cs
    - src/McpAuth/Dcr/DcrHostedService.cs
    - tests/McpAuth.Tests/Dcr/DcrPersistenceTests.cs
    - tests/McpAuth.Tests/Dcr/DcrClientTests.cs
    - tests/McpAuth.Tests/Dcr/DcrHostedServiceTests.cs
  modified:
    - src/McpAuth/McpAuth.csproj

key-decisions:
  - "InternalsVisibleTo for McpAuth.Tests to access internal DCR types"
  - "DcrPersistence uses mcp-oauth-client.json filename per plan spec"
  - "IHostedService (not BackgroundService) ensures DCR completes before Kestrel accepts connections"

patterns-established:
  - "IHostedService pattern: async startup operations that must complete before server accepts requests"
  - "JSON file persistence: DcrPersistence reads/writes local JSON files with graceful handling of missing/corrupt files"
  - "OIDC discovery: registration_endpoint resolved from .well-known/openid-configuration, never hardcoded"

requirements-completed: [DCR-02, DCR-03, DCR-04]

# Metrics
duration: 4min
completed: 2026-03-22
---

# Phase 03 Plan 02: DCR Implementation Summary

**RFC 7591 Dynamic Client Registration with IHostedService startup orchestration and local JSON persistence for client_id reuse**

## Performance

- **Duration:** 4 min
- **Started:** 2026-03-22T07:44:29Z
- **Completed:** 2026-03-22T07:48:30Z
- **Tasks:** 2
- **Files modified:** 8

## Accomplishments
- DcrClient performs RFC 7591 POST with correct client_name, redirect_uris, grant_types, response_types, and token_endpoint_auth_method
- DcrPersistence reads/writes mcp-oauth-client.json with graceful handling of missing directories, missing files, and corrupted JSON
- DcrHostedService orchestrates the full DCR lifecycle: skip when Audience configured, load persisted client_id, or perform fresh registration
- All 17 DCR-specific unit tests pass, full regression suite (52 tests) green

## Task Commits

Each task was committed atomically:

1. **Task 1 RED: DcrPersistence and DcrClient tests** - `e891643` (test)
2. **Task 1 GREEN: DcrResponse, DcrPersistence, DcrClient** - `23a968f` (feat)
3. **Task 2 RED: DcrHostedService tests** - `d98f596` (test)
4. **Task 2 GREEN: DcrHostedService** - `7dc4005` (feat)

## Files Created/Modified
- `src/McpAuth/Dcr/DcrResponse.cs` - DTO with JsonPropertyName mappings for RFC 7591 response fields
- `src/McpAuth/Dcr/DcrPersistence.cs` - JSON file read/write for client_id persistence, handles missing/corrupt files
- `src/McpAuth/Dcr/DcrClient.cs` - HTTP POST for RFC 7591 registration with proper error handling
- `src/McpAuth/Dcr/DcrHostedService.cs` - IHostedService orchestrating DCR lifecycle at startup
- `src/McpAuth/McpAuth.csproj` - Added InternalsVisibleTo for test project
- `tests/McpAuth.Tests/Dcr/DcrPersistenceTests.cs` - 7 unit tests for JSON persistence
- `tests/McpAuth.Tests/Dcr/DcrClientTests.cs` - 4 unit tests for DCR HTTP client
- `tests/McpAuth.Tests/Dcr/DcrHostedServiceTests.cs` - 6 unit tests for hosted service lifecycle

## Decisions Made
- Added InternalsVisibleTo to McpAuth.csproj so test project can access internal DCR types without making them public
- Used IHostedService (not BackgroundService) per research Pitfall 4 -- StartAsync completes before Kestrel starts
- OIDC discovery used to resolve registration_endpoint dynamically -- never hardcoded

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 3 - Blocking] Added InternalsVisibleTo for test access**
- **Found during:** Task 1 (DcrPersistence and DcrClient implementation)
- **Issue:** DcrPersistence and DcrClient are internal classes per plan spec, but test project in separate assembly cannot access them
- **Fix:** Added `<InternalsVisibleTo Include="McpAuth.Tests" />` to McpAuth.csproj
- **Files modified:** src/McpAuth/McpAuth.csproj
- **Verification:** Tests compile and pass
- **Committed in:** 23a968f (Task 1 GREEN commit)

---

**Total deviations:** 1 auto-fixed (1 blocking)
**Impact on plan:** Standard .NET pattern for testing internal types. No scope creep.

## Issues Encountered
None

## Known Stubs
None - all DCR types are fully implemented with no placeholder data.

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- DCR types ready to be wired into AddMcpOAuth2 DI surface in Plan 03-03
- DcrHostedService needs DI registration in McpOAuth2ServiceCollectionExtensions
- McpAuthOptions.Validate() needs update to allow null Audience when DCR is enabled (Pitfall 6)

## Self-Check: PASSED

All 7 created files verified on disk. All 4 commit hashes verified in git log.

---
*Phase: 03-tool-level-authorization-and-dcr*
*Completed: 2026-03-22*
