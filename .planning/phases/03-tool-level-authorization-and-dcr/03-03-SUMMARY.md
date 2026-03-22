---
phase: 03-tool-level-authorization-and-dcr
plan: 03
subsystem: auth
tags: [di, dcr, jwt, authorization, mcp, per-tool-auth]

requires:
  - phase: 03-01
    provides: McpAuthorizeAttribute, IMcpAuthContext, McpAuthorizationFilter
  - phase: 03-02
    provides: DcrHostedService, DcrClient, DcrPersistence
  - phase: 02
    provides: AddMcpOAuth2 DI surface, JWT Bearer, PRM endpoint
provides:
  - Fully wired DI surface with auth filter, DCR services, and per-tool authorization
  - DiceServer using per-tool auth (no global RequireAuthorization)
  - Integration tests proving public + protected tool coexistence
  - DCR fallback documentation for manual Audience configuration
affects: [04-demo-tools-and-e2e]

tech-stack:
  added: []
  patterns: [conditional-dcr-registration, singleton-options-mutation, per-tool-authorization-filter]

key-files:
  created:
    - tests/McpAuth.Tests/Authorization/MixedToolAuthTests.cs
    - docs/dcr-fallback.md
  modified:
    - src/McpAuth/McpAuthOptions.cs
    - src/McpAuth/DependencyInjection/McpOAuth2ServiceCollectionExtensions.cs
    - src/DiceServer/Program.cs
    - tests/McpAuth.Tests/DiRegistrationTests.cs
    - tests/McpAuth.Tests/MiddlewarePipelineTests.cs

key-decisions:
  - "McpAuthOptions registered as singleton so DcrHostedService can mutate Audience at startup"
  - "AudienceValidator reads from options object dynamically (not captured value) to support DCR late-binding"
  - "McpAuthorizationFilter.Create() called without ILoggerFactory at registration time (filter resolves logger lazily)"

patterns-established:
  - "Conditional DI: DCR services only registered when Audience is null"
  - "Per-tool auth: WithRequestFilters + AddAuthorizationFilters instead of global RequireAuthorization"

requirements-completed: [AUTH-01, AUTH-02, AUTH-03, AUTH-04, AUTH-05, AUTH-06, DCR-02, DCR-03, DCR-04]

duration: 24min
completed: 2026-03-22
---

# Phase 03 Plan 03: DI Wiring and DiceServer Integration Summary

**Wired McpAuthorizationFilter + DCR services into AddMcpOAuth2(), made Audience optional, removed global RequireAuthorization from DiceServer for per-tool auth**

## Performance

- **Duration:** 24 min
- **Started:** 2026-03-22T08:04:31Z
- **Completed:** 2026-03-22T08:28:46Z
- **Tasks:** 2
- **Files modified:** 7

## Accomplishments
- McpAuthOptions.Audience is now nullable; Validate() only requires AuthServerUrl
- AddMcpOAuth2() registers McpAuthOptions singleton, IMcpAuthContext scoped, and DCR services conditionally
- DiceServer uses WithRequestFilters + AddAuthorizationFilters instead of global RequireAuthorization
- 69 tests pass (66 existing + 3 new MixedToolAuth tests, no regression)
- DCR fallback documentation covers manual client registration

## Task Commits

Each task was committed atomically:

1. **Task 1: Update McpAuthOptions, AddMcpOAuth2, and DiceServer wiring** - `807d771` (feat)
2. **Task 2: Create MixedToolAuth integration tests and DCR-04 fallback documentation** - `c631bbf` (test)

## Files Created/Modified
- `src/McpAuth/McpAuthOptions.cs` - Audience now nullable, ValidateForTokenValidation() added
- `src/McpAuth/DependencyInjection/McpOAuth2ServiceCollectionExtensions.cs` - Registers singleton options, scoped IMcpAuthContext, conditional DCR services
- `src/DiceServer/Program.cs` - Per-tool auth via WithRequestFilters, removed RequireAuthorization
- `tests/McpAuth.Tests/DiRegistrationTests.cs` - 7 new Phase 3 DI tests
- `tests/McpAuth.Tests/MiddlewarePipelineTests.cs` - Updated: unauthenticated requests no longer get HTTP 401
- `tests/McpAuth.Tests/Authorization/MixedToolAuthTests.cs` - 3 integration tests for mixed public/protected tools
- `docs/dcr-fallback.md` - Manual Audience configuration guide (DCR-04)

## Decisions Made
- McpAuthOptions registered as singleton (not Options pattern) so DcrHostedService can mutate Audience directly at startup
- AudienceValidator reads `options.Audience` dynamically from the captured singleton reference, not a snapshot value
- McpAuthorizationFilter.Create() called without ILoggerFactory -- the filter uses its optional parameter

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Updated MiddlewarePipelineTests to match new behavior**
- **Found during:** Task 1
- **Issue:** UnauthenticatedRequest_ToProtectedEndpoint_Returns401 test expected HTTP 401, but RequireAuthorization was removed
- **Fix:** Changed test to assert NOT 401 (unauthenticated requests now reach MCP handler)
- **Files modified:** tests/McpAuth.Tests/MiddlewarePipelineTests.cs
- **Verification:** All 69 tests pass
- **Committed in:** 807d771 (Task 1 commit)

---

**Total deviations:** 1 auto-fixed (1 bug fix)
**Impact on plan:** Test update was necessary and expected (plan mentioned this fix). No scope creep.

## Issues Encountered
None

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- Phase 03 is complete: all DI wiring, per-tool auth filter, DCR services connected
- Ready for Phase 04: implementing actual dice tools (public 1d6 + protected XdY) and E2E testing
- DiceServer has the auth infrastructure but no tools registered yet

---
*Phase: 03-tool-level-authorization-and-dcr*
*Completed: 2026-03-22*
