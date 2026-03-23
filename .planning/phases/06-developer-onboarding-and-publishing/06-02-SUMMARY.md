---
phase: 06-developer-onboarding-and-publishing
plan: 02
subsystem: docs
tags: [usage-guide, oauth2, keycloak, github-packages, troubleshooting]

requires:
  - phase: 05-api-documentation-and-packaging
    provides: XML doc comments and NuGet package metadata
provides:
  - Complete usage guide (docs/usage.md) with integration, options reference, architecture, verification, feed setup, and troubleshooting
affects: [06-developer-onboarding-and-publishing]

tech-stack:
  added: []
  patterns: [documentation-from-source-code, curl-based-verification]

key-files:
  created: [docs/usage.md]
  modified: []

key-decisions:
  - "Derived verification curl commands directly from scripts/e2e-validate.sh for consistency"
  - "Included NuGet.Config XML example for CI/CD feed setup alongside CLI approach"

patterns-established:
  - "Usage guide structure: Integration > Options Reference > Architecture > Verification > Install > Troubleshooting > API Reference"

requirements-completed: [DOC-03, PKG-04]

duration: 2min
completed: 2026-03-23
---

# Phase 06 Plan 02: Usage Guide Summary

**Comprehensive docs/usage.md with all 7 McpAuthOptions properties, architecture internals (DCR, filter, JWT Bearer), E2E curl verification, GitHub Packages feed setup, and 7 troubleshooting entries**

## Performance

- **Duration:** 2 min
- **Started:** 2026-03-23T21:05:58Z
- **Completed:** 2026-03-23T21:08:35Z
- **Tasks:** 1
- **Files modified:** 1

## Accomplishments
- Created 505-line usage guide covering all 8 required sections
- Documented all 7 McpAuthOptions properties with types, defaults, and descriptions
- Explained architecture internals: DcrHostedService lifecycle, McpAuthorizationFilter pipeline, JWT Bearer configuration
- Provided concrete curl commands for E2E verification (PRM, public tool, protected tool with full DCR flow)
- Documented GitHub Packages feed setup with classic PAT requirement and NuGet.Config alternative
- Listed 7 common error messages with causes and fixes in troubleshooting section

## Task Commits

Each task was committed atomically:

1. **Task 1: Create docs/usage.md with advanced guide** - `504d63e` (feat)

## Files Created/Modified
- `docs/usage.md` - Complete usage guide with integration, options reference, architecture, verification, feed setup, troubleshooting, and API reference

## Decisions Made
- Derived verification curl commands directly from `scripts/e2e-validate.sh` for consistency with actual E2E tests
- Included NuGet.Config XML example alongside CLI approach for CI/CD teams

## Deviations from Plan

None - plan executed exactly as written.

## Issues Encountered
None

## User Setup Required
None - no external service configuration required.

## Known Stubs
None - all sections contain substantive content derived from source code.

## Next Phase Readiness
- Usage guide complete, ready for plan 03 (if any remaining plans in phase)
- Documentation suite now covers: README quickstart + detailed usage guide

## Self-Check: PASSED

- FOUND: docs/usage.md
- FOUND: .planning/phases/06-developer-onboarding-and-publishing/06-02-SUMMARY.md
- FOUND: commit 504d63e

---
*Phase: 06-developer-onboarding-and-publishing*
*Completed: 2026-03-23*
