---
phase: 04-demo-server-and-end-to-end-validation
plan: 01
subsystem: api
tags: [mcp, dice-tools, oauth2, authorization, integration-tests]

# Dependency graph
requires:
  - phase: 03-tool-level-authorization-and-dcr
    provides: McpAuthorize attribute, McpAuthorizationFilter, IMcpAuthContext, AddMcpOAuth2 DI surface
provides:
  - DiceTools with RollD6 (public) and RollXdY (protected with dice:roll scope)
  - DiceServer Program.cs fully wired with tool registration and ScopesSupported
  - Unit tests for all tool behaviors including reflection attribute checks
  - Integration tests for tool listing, PRM scopes, public access, protected rejection
affects: [04-02-PLAN, e2e-validation]

# Tech tracking
tech-stack:
  added: []
  patterns: [sealed-class-for-mcp-tool-type, snake-case-tool-names-in-mcp-sdk]

key-files:
  created:
    - src/DiceServer/DiceTools.cs
    - tests/McpAuth.Tests/DiceToolsTests.cs
    - tests/McpAuth.Tests/DiceServerIntegrationTests.cs
  modified:
    - src/DiceServer/Program.cs

key-decisions:
  - "DiceTools changed from static to sealed class -- WithTools<T> generic constraint requires non-static type"
  - "MCP SDK auto-converts method names to snake_case (RollD6 -> roll_d6, RollXdY -> roll_xd_y)"
  - "Integration tests use initialize+notification handshake before tools/list and tools/call"

patterns-established:
  - "MCP tool class: sealed (not static) with static methods, decorated with [McpServerToolType]"
  - "Integration test helper: SendMcpRequest with SSE/JSON extraction and session management"

requirements-completed: [DEMO-01, DEMO-02, DEMO-03, DEMO-04]

# Metrics
duration: 7min
completed: 2026-03-22
---

# Phase 4 Plan 1: Dice Tools Implementation Summary

**DiceTools with public roll_d6 and protected roll_xd_y (dice:roll scope), wired into MCP server with 15 new tests (87 total passing)**

## Performance

- **Duration:** 7 min
- **Started:** 2026-03-22T09:57:40Z
- **Completed:** 2026-03-22T10:05:04Z
- **Tasks:** 2
- **Files modified:** 4

## Accomplishments
- DiceTools.cs with RollD6 (returns int 1-6, no auth) and RollXdY (returns JSON with rolls/total, requires dice:roll scope)
- Input validation enforced: x [1,100], y [2,1000] with ArgumentOutOfRangeException
- Program.cs registers tools via .WithTools<DiceTools>() and advertises dice:roll in PRM metadata
- 15 new Phase 4 tests: 11 unit + 4 integration, full suite 87/87 green

## Task Commits

Each task was committed atomically:

1. **Task 1: Create DiceTools.cs with unit tests** - `10404d8` (test: RED), `3f58a6f` (feat: GREEN)
2. **Task 2: Wire DiceTools into Program.cs and integration tests** - `2d0bc09` (feat)

_Note: Task 1 followed TDD with separate RED and GREEN commits._

## Files Created/Modified
- `src/DiceServer/DiceTools.cs` - Two MCP tools: RollD6 (public) and RollXdY (protected with dice:roll scope)
- `src/DiceServer/Program.cs` - Added .WithTools<DiceTools>() and ScopesSupported = ["dice:roll"]
- `tests/McpAuth.Tests/DiceToolsTests.cs` - 11 unit tests covering logic, validation, and attribute reflection
- `tests/McpAuth.Tests/DiceServerIntegrationTests.cs` - 4 integration tests: tool listing, PRM scopes, public access, auth rejection

## Decisions Made
- DiceTools changed from `static class` to `sealed class` because `WithTools<T>()` generic constraint requires non-static type (static methods still work via MCP SDK reflection)
- MCP SDK converts C# method names to snake_case automatically (RollD6 -> roll_d6, RollXdY -> roll_xd_y) -- integration tests use snake_case names
- Integration tests require MCP initialize handshake (initialize + notifications/initialized) before tools/list and tools/call work

## Deviations from Plan

### Auto-fixed Issues

**1. [Rule 1 - Bug] Changed DiceTools from static to sealed class**
- **Found during:** Task 2 (wiring WithTools<DiceTools>)
- **Issue:** C# compiler error CS0718: static types cannot be used as type arguments for WithTools<T>()
- **Fix:** Changed `public static class DiceTools` to `public sealed class DiceTools` (static methods preserved)
- **Files modified:** src/DiceServer/DiceTools.cs
- **Verification:** Build succeeds, all tests pass
- **Committed in:** 2d0bc09 (Task 2 commit)

**2. [Rule 1 - Bug] Used snake_case tool names in integration tests**
- **Found during:** Task 2 (integration test failures)
- **Issue:** MCP SDK auto-converts method names to snake_case (roll_d6, roll_xd_y) but tests used PascalCase
- **Fix:** Updated all tools/call and assertion strings to use snake_case names
- **Files modified:** tests/McpAuth.Tests/DiceServerIntegrationTests.cs
- **Verification:** All 4 integration tests pass
- **Committed in:** 2d0bc09 (Task 2 commit)

---

**Total deviations:** 2 auto-fixed (2 bug fixes)
**Impact on plan:** Both fixes necessary for correctness. No scope creep.

## Issues Encountered
- Build cache corruption (MSBuild obj directory stale files) required `rm -rf obj` to resolve -- intermittent environment issue, not a code problem

## User Setup Required
None - no external service configuration required.

## Next Phase Readiness
- DiceTools complete and tested, ready for E2E validation with Keycloak
- Plan 04-02 can proceed to set up dice:roll scope in Keycloak and run full OAuth2 flow

---
*Phase: 04-demo-server-and-end-to-end-validation*
*Completed: 2026-03-22*
