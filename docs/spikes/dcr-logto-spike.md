# DCR Spike: LogTo Anonymous Dynamic Client Registration

## Objective

Determine if LogTo supports anonymous DCR (RFC 7591) as required by the MCP specification.

## Background

The MCP specification (2025-03-26) states servers SHOULD support Dynamic Client Registration
(RFC 7591) to allow MCP clients to register automatically. This spike tests whether the
LogTo instance at https://auth.aretaslab.tech supports this capability.

LogTo is built on `node-oidc-provider` (panva/node-oidc-provider). Source code analysis
of LogTo's OIDC initialization (`packages/core/src/oidc/init.ts`) suggests the
`features.registration` option is NOT enabled, which would mean the `/oidc/reg` endpoint
does not exist. This spike confirms that hypothesis with real HTTP evidence.

## Evidence

### 1. OIDC Discovery Check

**Command:**
```bash
curl -s https://auth.aretaslab.tech/oidc/.well-known/openid-configuration | jq .
```

**Response:**
```json
{
  "authorization_endpoint": "https://auth.aretaslab.tech/oidc/auth",
  "claims_parameter_supported": false,
  "claims_supported": [
    "sub", "name", "family_name", "given_name", "middle_name", "nickname",
    "preferred_username", "profile", "picture", "website", "gender", "birthdate",
    "zoneinfo", "locale", "updated_at", "username", "created_at", "email",
    "email_verified", "phone_number", "phone_number_verified", "address",
    "custom_data", "identities", "sso_identities", "roles", "organizations",
    "organization_data", "organization_roles", "sid", "auth_time", "iss"
  ],
  "code_challenge_methods_supported": ["S256"],
  "end_session_endpoint": "https://auth.aretaslab.tech/oidc/session/end",
  "grant_types_supported": [
    "implicit", "authorization_code", "refresh_token",
    "client_credentials", "urn:ietf:params:oauth:grant-type:token-exchange"
  ],
  "issuer": "https://auth.aretaslab.tech/oidc",
  "jwks_uri": "https://auth.aretaslab.tech/oidc/jwks",
  "authorization_response_iss_parameter_supported": true,
  "response_modes_supported": ["form_post", "fragment", "query"],
  "response_types_supported": ["code id_token", "code", "id_token", "none"],
  "scopes_supported": [
    "openid", "offline_access", "profile", "email", "phone", "address",
    "custom_data", "identities", "roles", "urn:logto:scope:organizations",
    "urn:logto:scope:organization_roles", "urn:logto:scope:sessions"
  ],
  "subject_types_supported": ["public"],
  "token_endpoint_auth_methods_supported": [
    "client_secret_basic", "client_secret_jwt", "client_secret_post",
    "private_key_jwt", "none"
  ],
  "token_endpoint_auth_signing_alg_values_supported": [
    "HS256", "RS256", "PS256", "ES256", "EdDSA"
  ],
  "token_endpoint": "https://auth.aretaslab.tech/oidc/token",
  "id_token_signing_alg_values_supported": ["ES384"],
  "pushed_authorization_request_endpoint": "https://auth.aretaslab.tech/oidc/request",
  "request_parameter_supported": false,
  "request_uri_parameter_supported": false,
  "userinfo_endpoint": "https://auth.aretaslab.tech/oidc/me",
  "introspection_endpoint": "https://auth.aretaslab.tech/oidc/token/introspection",
  "revocation_endpoint": "https://auth.aretaslab.tech/oidc/token/revocation",
  "backchannel_logout_supported": true,
  "backchannel_logout_session_supported": true,
  "claim_types_supported": ["normal"]
}
```

**Analysis:** The `registration_endpoint` field does NOT appear in the OIDC discovery response. This is the first indicator that LogTo does not support Dynamic Client Registration. Per the OpenID Connect Discovery specification, when an OP supports DCR, it MUST advertise the `registration_endpoint` in its discovery document.

### 2. DCR Request (RFC 7591)

**Command:**
```bash
curl -s -w "\n%{http_code}" -X POST https://auth.aretaslab.tech/oidc/reg \
  -H "Content-Type: application/json" \
  -d '{
    "client_name": "MCP Dice Server Test",
    "redirect_uris": ["http://localhost:3000/callback"],
    "grant_types": ["authorization_code"],
    "response_types": ["code"],
    "token_endpoint_auth_method": "none"
  }'
```

**HTTP Status:** 404

**Response:**
```json
{
  "code": "oidc.invalid_request",
  "message": "Request is invalid.",
  "error": "invalid_request",
  "error_description": "unrecognized route or not allowed method (POST on /reg)"
}
```

**Analysis:** The DCR endpoint returns a 404 error with the description "unrecognized route or not allowed method (POST on /reg)". This confirms that LogTo does not have the DCR endpoint enabled. The error comes from the underlying `node-oidc-provider` framework, which returns this message when a route is not registered because the corresponding feature is disabled.

## Conclusion

**Soporta DCR anonimo: NO**

LogTo does not support anonymous Dynamic Client Registration (RFC 7591). The evidence is conclusive:

1. The OIDC discovery document does not include a `registration_endpoint` field
2. A POST request to the conventional `/oidc/reg` endpoint returns HTTP 404 with "unrecognized route"

This is consistent with LogTo's architecture: it is built on `node-oidc-provider`, which supports DCR as an optional feature (`features.registration`), but LogTo does not enable this feature in its OIDC provider initialization.

## Estrategia para Phase 3

Since LogTo does not support anonymous DCR, the MCP library needs an alternative strategy for client registration. The MCP specification (2025-03-26) acknowledges this scenario: when DCR is not supported, servers must "provide alternative ways to obtain a client ID."

### Recommended Alternative: Manual Registration + Configuration

For Phase 3, the recommended approach is:

1. **Manual client registration via LogTo Admin Console** (`https://auth-admin.aretaslab.tech`): Register the MCP application as a "Traditional Web" application in LogTo's admin console. This provides a `client_id` and `client_secret`.

2. **Configuration-based client ID**: The MCP server reads the pre-registered `client_id` from configuration (environment variables or `appsettings.json`). This is the simplest approach and aligns with the MCP spec's allowance for "alternative ways to obtain a client ID."

3. **Document the registration steps**: The library documentation should include clear instructions for registering a new application in LogTo when setting up a new MCP server.

### Alternative Considered: LogTo Management API

LogTo provides a Management API at `/api/applications` that can programmatically create applications. This would require:
- A pre-registered Machine-to-Machine (M2M) application in LogTo
- M2M authentication (client_credentials grant) to obtain an access token
- API calls to create new applications on behalf of MCP clients

This approach is more complex and still requires a pre-registered M2M application, so it does not solve the "zero configuration" problem. It may be useful in the future for multi-tenant scenarios but is unnecessary for v1.

### Impact on Library Design

The `McpAuth` library should:
- Accept `client_id` (and optionally `client_secret`) via configuration
- NOT attempt DCR automatically (since LogTo does not support it)
- Expose the Protected Resource Metadata endpoint (`/.well-known/oauth-protected-resource`) so MCP clients can discover the authorization server
- Leave a hook/extension point for future DCR support if the authorization server is changed (e.g., to Keycloak, which does support DCR)

**Date:** 2026-03-20
**LogTo version:** Remote instance at https://auth.aretaslab.tech (via Cloudflare Tunnel)
