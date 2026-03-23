---
plan: 01-02
phase: 01-foundation-and-dcr-spike
status: complete
completed: 2026-03-20
commits:
  - 076ef22
  - 3b74796
key-files:
  created:
    - docs/spikes/dcr-logto-spike.md
    - docs/spikes/dcr-alternatives-spike.md
---

## Objective

Execute the DCR spike against the live LogTo instance and document whether anonymous Dynamic Client Registration (RFC 7591) is supported, with real HTTP evidence. Extended to evaluate Keycloak and Casdoor as alternatives.

## Results

### LogTo (primary target)

**Finding: NO — LogTo does not support anonymous DCR**

- `registration_endpoint` absent from OIDC discovery
- `POST /oidc/reg` returns HTTP 404 ("unrecognized route")
- Root cause: LogTo is built on `node-oidc-provider` with DCR feature disabled

### Keycloak

**Finding: YES — with post-start configuration**

- `registration_endpoint` present in OIDC discovery
- Anonymous DCR blocked by default ("Trusted Hosts" policy returns HTTP 403)
- Works after deleting Trusted Hosts policy via Admin API (HTTP 201)
- This is the likely cause of previous Keycloak failures

### Casdoor (all-in-one image)

**Finding: YES — out of the box**

- `registration_endpoint` present in OIDC discovery
- Anonymous DCR returns HTTP 201 with no additional configuration
- Single `docker run casbin/casdoor-all-in-one:latest` — no external DB needed

## Decisions

- LogTo is not suitable for DCR-based flows; replaced as auth server for this project
- **Casdoor** is the recommended replacement: zero-config DCR, single Docker image
- Keycloak is a viable fallback but requires automation to remove the Trusted Hosts policy at startup
- The `McpAuth` library can now implement full DCR support (not just config-based client_id)

## Deviations

- Scope extended beyond LogTo to include Keycloak and Casdoor alternatives (user request)
- Keycloak spike revealed why previous attempts failed: Trusted Hosts policy blocks all anonymous requests by default

## Self-Check: PASSED

All findings backed by real HTTP evidence. Two spike documents committed with actual responses.
