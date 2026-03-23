#!/bin/bash
# Creates a Keycloak realm configured for MCP OAuth2 with anonymous DCR enabled.
# Idempotent: safe to run multiple times — verifies and corrects state.
#
# Required env vars: KC_REALM, KC_AUDIENCE, KC_SCOPE, KC_ADMIN_PASSWORD
# Optional env vars: KC_URL (default: https://auth.aretaslab.tech),
#                    KC_ADMIN_USER (default: admin)
#
# Usage:
#   KC_REALM=mcp-dice KC_AUDIENCE=dice-server KC_SCOPE=dice:roll \
#     KC_ADMIN_PASSWORD=admin ./scripts/keycloak-create-realm.sh
#
# Requires: curl, jq

set -euo pipefail

KC_URL="${KC_URL:-https://auth.aretaslab.tech}"
KC_REALM="${KC_REALM:?KC_REALM is required (e.g., mcp-dice)}"
KC_AUDIENCE="${KC_AUDIENCE:?KC_AUDIENCE is required (e.g., dice-server)}"
KC_SCOPE="${KC_SCOPE:?KC_SCOPE is required (e.g., dice:roll)}"
KC_ADMIN_USER="${KC_ADMIN_USER:-admin}"
KC_ADMIN_PASSWORD="${KC_ADMIN_PASSWORD:?KC_ADMIN_PASSWORD is required}"

# Step 1: Get admin token from master realm
echo "==> Getting admin token from master realm..."
ADMIN_TOKEN=$(curl -sf -X POST "$KC_URL/realms/master/protocol/openid-connect/token" \
  -d "client_id=admin-cli&username=$KC_ADMIN_USER&password=$KC_ADMIN_PASSWORD&grant_type=password" \
  | jq -r '.access_token')

if [ "$ADMIN_TOKEN" = "null" ] || [ -z "$ADMIN_TOKEN" ]; then
  echo "ERROR: Failed to obtain admin token" >&2
  exit 1
fi
echo "    Admin token obtained."

# Step 2: Create or verify realm
echo "==> Checking realm '$KC_REALM'..."
REALM_STATUS=$(curl -s -o /dev/null -w "%{http_code}" \
  -H "Authorization: Bearer $ADMIN_TOKEN" \
  "$KC_URL/admin/realms/$KC_REALM")

if [ "$REALM_STATUS" = "404" ]; then
  echo "    Realm not found. Creating..."
  curl -sf -X POST "$KC_URL/admin/realms" \
    -H "Authorization: Bearer $ADMIN_TOKEN" \
    -H "Content-Type: application/json" \
    -d "{\"realm\": \"$KC_REALM\", \"enabled\": true, \"registrationAllowed\": false}"
  echo "    Realm '$KC_REALM' created."
elif [ "$REALM_STATUS" = "200" ]; then
  echo "    Realm '$KC_REALM' exists. Verifying enabled state..."
  REALM_ENABLED=$(curl -sf -H "Authorization: Bearer $ADMIN_TOKEN" \
    "$KC_URL/admin/realms/$KC_REALM" | jq -r '.enabled')
  if [ "$REALM_ENABLED" != "true" ]; then
    echo "    Realm is disabled. Enabling..."
    curl -sf -X PUT "$KC_URL/admin/realms/$KC_REALM" \
      -H "Authorization: Bearer $ADMIN_TOKEN" \
      -H "Content-Type: application/json" \
      -d '{"enabled": true}'
    echo "    Realm enabled."
  else
    echo "    Realm is enabled."
  fi
else
  echo "ERROR: Unexpected HTTP status $REALM_STATUS when checking realm" >&2
  exit 1
fi

# Step 3: Remove Trusted Hosts policy (enable anonymous DCR)
echo "==> Checking Trusted Hosts policy for anonymous DCR..."
POLICY_ID=$(curl -sf -H "Authorization: Bearer $ADMIN_TOKEN" \
  "$KC_URL/admin/realms/$KC_REALM/components?type=org.keycloak.services.clientregistration.policy.ClientRegistrationPolicy" \
  | jq -r '.[] | select(.name=="Trusted Hosts" and .subType=="anonymous") | .id')

if [ -n "$POLICY_ID" ]; then
  echo "    Removing Trusted Hosts policy (id=$POLICY_ID)..."
  curl -sf -X DELETE -H "Authorization: Bearer $ADMIN_TOKEN" \
    "$KC_URL/admin/realms/$KC_REALM/components/$POLICY_ID"
  echo "    Trusted Hosts policy removed."
else
  echo "    Trusted Hosts policy already removed."
fi

# Step 4: Create or verify client scope
echo "==> Checking client scope '$KC_SCOPE'..."
EXISTING_SCOPE=$(curl -sf -H "Authorization: Bearer $ADMIN_TOKEN" \
  "$KC_URL/admin/realms/$KC_REALM/client-scopes" \
  | jq -r ".[] | select(.name==\"$KC_SCOPE\") | .id")

if [ -n "$EXISTING_SCOPE" ]; then
  SCOPE_ID="$EXISTING_SCOPE"
  echo "    Scope '$KC_SCOPE' already exists (id=$SCOPE_ID)."
else
  echo "    Creating scope '$KC_SCOPE'..."
  curl -sf -X POST "$KC_URL/admin/realms/$KC_REALM/client-scopes" \
    -H "Authorization: Bearer $ADMIN_TOKEN" \
    -H "Content-Type: application/json" \
    -d "{
      \"name\": \"$KC_SCOPE\",
      \"protocol\": \"openid-connect\",
      \"attributes\": {
        \"include.in.token.scope\": \"true\",
        \"display.on.consent.screen\": \"true\"
      }
    }"

  SCOPE_ID=$(curl -sf -H "Authorization: Bearer $ADMIN_TOKEN" \
    "$KC_URL/admin/realms/$KC_REALM/client-scopes" \
    | jq -r ".[] | select(.name==\"$KC_SCOPE\") | .id")
  echo "    Scope '$KC_SCOPE' created (id=$SCOPE_ID)."
fi

# Step 5: Create or verify audience mapper
MAPPER_NAME="${KC_AUDIENCE}-audience"
echo "==> Checking audience mapper '$MAPPER_NAME'..."
EXISTING_MAPPER=$(curl -sf -H "Authorization: Bearer $ADMIN_TOKEN" \
  "$KC_URL/admin/realms/$KC_REALM/client-scopes/$SCOPE_ID/protocol-mappers/models" \
  | jq -r ".[] | select(.name==\"$MAPPER_NAME\")")

EXISTING_MAPPER_ID=$(echo "$EXISTING_MAPPER" | jq -r '.id // empty')

if [ -n "$EXISTING_MAPPER_ID" ]; then
  # Verify audience value matches
  CURRENT_AUDIENCE=$(echo "$EXISTING_MAPPER" | jq -r '.config["included.custom.audience"] // empty')
  if [ "$CURRENT_AUDIENCE" != "$KC_AUDIENCE" ]; then
    echo "    Audience mismatch ($CURRENT_AUDIENCE != $KC_AUDIENCE). Updating..."
    curl -sf -X PUT "$KC_URL/admin/realms/$KC_REALM/client-scopes/$SCOPE_ID/protocol-mappers/models/$EXISTING_MAPPER_ID" \
      -H "Authorization: Bearer $ADMIN_TOKEN" \
      -H "Content-Type: application/json" \
      -d "{
        \"id\": \"$EXISTING_MAPPER_ID\",
        \"name\": \"$MAPPER_NAME\",
        \"protocol\": \"openid-connect\",
        \"protocolMapper\": \"oidc-audience-mapper\",
        \"config\": {
          \"included.client.audience\": \"\",
          \"included.custom.audience\": \"$KC_AUDIENCE\",
          \"access.token.claim\": \"true\",
          \"id.token.claim\": \"false\"
        }
      }"
    echo "    Audience mapper updated."
  else
    echo "    Audience mapper '$MAPPER_NAME' already exists and is correct."
  fi
else
  echo "    Creating audience mapper '$MAPPER_NAME'..."
  curl -sf -X POST "$KC_URL/admin/realms/$KC_REALM/client-scopes/$SCOPE_ID/protocol-mappers/models" \
    -H "Authorization: Bearer $ADMIN_TOKEN" \
    -H "Content-Type: application/json" \
    -d "{
      \"name\": \"$MAPPER_NAME\",
      \"protocol\": \"openid-connect\",
      \"protocolMapper\": \"oidc-audience-mapper\",
      \"config\": {
        \"included.client.audience\": \"\",
        \"included.custom.audience\": \"$KC_AUDIENCE\",
        \"access.token.claim\": \"true\",
        \"id.token.claim\": \"false\"
      }
    }" > /dev/null
  echo "    Audience mapper created (aud=$KC_AUDIENCE)."
fi

# Step 6: Make scope a realm default
echo "==> Making '$KC_SCOPE' a realm default scope..."
curl -sf -o /dev/null -X PUT \
  "$KC_URL/admin/realms/$KC_REALM/default-default-client-scopes/$SCOPE_ID" \
  -H "Authorization: Bearer $ADMIN_TOKEN"
echo "    '$KC_SCOPE' is a realm default scope."

# Step 7: Print endpoints
echo ""
echo "=== Realm '$KC_REALM' configured ==="
echo ""
echo "Endpoints:"
echo "  Discovery:     $KC_URL/realms/$KC_REALM/.well-known/openid-configuration"
echo "  Authorization: $KC_URL/realms/$KC_REALM/protocol/openid-connect/auth"
echo "  Token:         $KC_URL/realms/$KC_REALM/protocol/openid-connect/token"
echo "  DCR:           $KC_URL/realms/$KC_REALM/clients-registrations/openid-connect"
echo "  Admin API:     $KC_URL/admin/realms/$KC_REALM"
