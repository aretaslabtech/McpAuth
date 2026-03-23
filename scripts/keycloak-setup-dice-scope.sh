#!/bin/bash
# Creates the dice:roll client scope in Keycloak realm mcp-dice
# and makes it a realm default scope so all clients (including DCR) get it.
#
# Usage: KC_ADMIN_PASSWORD=<password> ./scripts/keycloak-setup-dice-scope.sh
# Requires: curl, jq

set -euo pipefail

KC_URL="${KC_URL:-https://auth.aretaslab.tech}"
KC_REALM="${KC_REALM:-mcp-dice}"
KC_ADMIN_USER="${KC_ADMIN_USER:-admin}"
KC_ADMIN_PASSWORD="${KC_ADMIN_PASSWORD:?KC_ADMIN_PASSWORD is required}"

echo "==> Getting admin token from master realm..."
ADMIN_TOKEN=$(curl -sf -X POST "$KC_URL/realms/master/protocol/openid-connect/token" \
  -d "client_id=admin-cli&username=$KC_ADMIN_USER&password=$KC_ADMIN_PASSWORD&grant_type=password" \
  | jq -r '.access_token')

if [ "$ADMIN_TOKEN" = "null" ] || [ -z "$ADMIN_TOKEN" ]; then
  echo "ERROR: Failed to obtain admin token" >&2
  exit 1
fi
echo "    Admin token obtained."

echo "==> Checking if dice:roll scope already exists..."
EXISTING=$(curl -sf -H "Authorization: Bearer $ADMIN_TOKEN" \
  "$KC_URL/admin/realms/$KC_REALM/client-scopes" \
  | jq -r '.[] | select(.name=="dice:roll") | .id')

if [ -n "$EXISTING" ]; then
  echo "    dice:roll scope already exists (id=$EXISTING). Skipping creation."
  SCOPE_ID="$EXISTING"
else
  echo "==> Creating dice:roll client scope..."
  curl -sf -X POST "$KC_URL/admin/realms/$KC_REALM/client-scopes" \
    -H "Authorization: Bearer $ADMIN_TOKEN" \
    -H "Content-Type: application/json" \
    -d '{
      "name": "dice:roll",
      "protocol": "openid-connect",
      "attributes": {
        "include.in.token.scope": "true",
        "display.on.consent.screen": "true"
      }
    }'

  SCOPE_ID=$(curl -sf -H "Authorization: Bearer $ADMIN_TOKEN" \
    "$KC_URL/admin/realms/$KC_REALM/client-scopes" \
    | jq -r '.[] | select(.name=="dice:roll") | .id')
  echo "    Created dice:roll scope (id=$SCOPE_ID)."
fi

echo "==> Making dice:roll a realm default scope..."
HTTP_CODE=$(curl -sf -o /dev/null -w "%{http_code}" -X PUT \
  "$KC_URL/admin/realms/$KC_REALM/default-default-client-scopes/$SCOPE_ID" \
  -H "Authorization: Bearer $ADMIN_TOKEN" || echo "409")
echo "    Default scope assignment: HTTP $HTTP_CODE"

echo "==> Adding audience mapper (aud=dice-server) to dice:roll scope..."
MAPPER_EXISTS=$(curl -sf -H "Authorization: Bearer $ADMIN_TOKEN" \
  "$KC_URL/admin/realms/$KC_REALM/client-scopes/$SCOPE_ID/protocol-mappers/models" \
  | jq -r '.[] | select(.name=="dice-server-audience") | .id')

if [ -n "$MAPPER_EXISTS" ]; then
  echo "    Audience mapper already exists. Skipping."
else
  curl -sf -X POST "$KC_URL/admin/realms/$KC_REALM/client-scopes/$SCOPE_ID/protocol-mappers/models" \
    -H "Authorization: Bearer $ADMIN_TOKEN" \
    -H "Content-Type: application/json" \
    -d '{
      "name": "dice-server-audience",
      "protocol": "openid-connect",
      "protocolMapper": "oidc-audience-mapper",
      "config": {
        "included.client.audience": "",
        "included.custom.audience": "dice-server",
        "access.token.claim": "true",
        "id.token.claim": "false"
      }
    }' > /dev/null
  echo "    Audience mapper created (aud=dice-server)."
fi

echo ""
echo "=== dice:roll scope configured in realm $KC_REALM ==="
