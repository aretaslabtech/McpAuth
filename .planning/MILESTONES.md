# Milestones

## v1.0 MVP (Shipped: 2026-03-23)

**Phases completed:** 5 phases, 12 plans, 17 tasks

**Key accomplishments:**

- .NET 9 solution with McpAuth multi-target library, DiceServer web app, and xUnit test project -- all wired to MCP SDK with project references
- Finding: NO — LogTo does not support anonymous DCR
- Docker Compose with reverse proxy config, credential template, and complete VPS provisioning runbook for mcp-dice realm with anonymous DCR
- Keycloak live at auth.aretaslab.tech with mcp-dice realm, anonymous DCR returning HTTP 201, and persistent storage
- AddMcpOAuth2() extension wrapping JWT Bearer + MCP challenge scheme + authorization with strict audience validation and 1-minute ClockSkew default
- MapMcpOAuth2Metadata() extension + DiceServer wired with AddMcpOAuth2/MapMcp + 21 Phase2 integration and unit tests passing
- Objective:
- RFC 7591 Dynamic Client Registration with IHostedService startup orchestration and local JSON persistence for client_id reuse
- Wired McpAuthorizationFilter + DCR services into AddMcpOAuth2(), made Audience optional, removed global RequireAuthorization from DiceServer for per-tool auth
- Scoped IMcpAuthContext factory bridged to HttpContext.Items via IHttpContextAccessor, closing the AUTH-06 verification gap
- DiceTools with public roll_d6 and protected roll_xd_y (dice:roll scope), wired into MCP server with 15 new tests (87 total passing)

---
