#!/bin/bash
# End-to-end validation of the MCP OAuth2 flow.
# Requires: DiceServer running on localhost:3000, Keycloak accessible, dice:roll scope configured.
#
# Usage: KC_ADMIN_PASSWORD=<password> ./scripts/e2e-validate.sh
# Requires: curl, jq

set -euo pipefail

KC_URL="${KC_URL:-https://auth.aretaslab.tech}"
KC_REALM="${KC_REALM:-mcp-dice}"
MCP_URL="${MCP_URL:-http://localhost:3000}"
KC_ADMIN_USER="${KC_ADMIN_USER:-admin}"
KC_ADMIN_PASSWORD="${KC_ADMIN_PASSWORD:?KC_ADMIN_PASSWORD is required}"

PASS=0
FAIL=0

check() {
  local name="$1" result="$2"
  if [ "$result" = "PASS" ]; then
    echo "  [PASS] $name"
    PASS=$((PASS + 1))
  else
    echo "  [FAIL] $name -- $result"
    FAIL=$((FAIL + 1))
  fi
}

echo "=== E2E Validation: MCP OAuth2 Dice Server ==="
echo ""

# Step 1: Register a test client via DCR (or reuse existing)
echo "--- Step 1: Register test client via DCR ---"
REG_ENDPOINT=$(curl -sf "$KC_URL/realms/$KC_REALM/.well-known/openid-configuration" | jq -r '.registration_endpoint')
DCR_RESPONSE=$(curl -sf -X POST "$REG_ENDPOINT" \
  -H "Content-Type: application/json" \
  -d '{
    "client_name": "e2e-test-client",
    "grant_types": ["client_credentials"],
    "token_endpoint_auth_method": "client_secret_basic"
  }')
CLIENT_ID=$(echo "$DCR_RESPONSE" | jq -r '.client_id')
CLIENT_SECRET=$(echo "$DCR_RESPONSE" | jq -r '.client_secret')
echo "  Registered client: $CLIENT_ID"

# Step 2: Obtain token WITH dice:roll scope
echo ""
echo "--- Step 2: Obtain token with dice:roll scope ---"
TOKEN_RESPONSE=$(curl -sf -X POST "$KC_URL/realms/$KC_REALM/protocol/openid-connect/token" \
  -d "client_id=$CLIENT_ID&client_secret=$CLIENT_SECRET&grant_type=client_credentials&scope=dice:roll")
TOKEN=$(echo "$TOKEN_RESPONSE" | jq -r '.access_token')
TOKEN_SCOPES=$(echo "$TOKEN_RESPONSE" | jq -r '.scope')
echo "  Token scopes: $TOKEN_SCOPES"

if echo "$TOKEN_SCOPES" | grep -q "dice:roll"; then
  check "Token contains dice:roll scope" "PASS"
else
  check "Token contains dice:roll scope" "scope claim = $TOKEN_SCOPES"
fi

# Step 3: Initialize MCP session
echo ""
echo "--- Step 3: Initialize MCP session ---"
INIT_RESPONSE=$(curl -sf -X POST "$MCP_URL/" \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26","capabilities":{},"clientInfo":{"name":"e2e-test","version":"1.0"}}}')
echo "  Init response: $(echo "$INIT_RESPONSE" | head -c 200)"

# Step 4: Call RollD6 (public, no token)
echo ""
echo "--- Step 4: Call RollD6 (public, no auth) ---"
D6_RESPONSE=$(curl -sf -X POST "$MCP_URL/" \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"RollD6","arguments":{}}}')
echo "  Response: $D6_RESPONSE"

if echo "$D6_RESPONSE" | jq -e '.result' >/dev/null 2>&1; then
  check "RollD6 without auth returns result" "PASS"
else
  check "RollD6 without auth returns result" "no result in response"
fi

# Step 5: Call RollXdY WITHOUT token (should fail)
echo ""
echo "--- Step 5: Call RollXdY WITHOUT auth (should fail) ---"
NOAUTH_RESPONSE=$(curl -sf -X POST "$MCP_URL/" \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"RollXdY","arguments":{"x":2,"y":6}}}')
echo "  Response: $NOAUTH_RESPONSE"

if echo "$NOAUTH_RESPONSE" | grep -q "Authentication required"; then
  check "RollXdY without auth returns auth error" "PASS"
else
  check "RollXdY without auth returns auth error" "did not get auth error"
fi

# Step 6: Call RollXdY WITH valid token (should succeed)
echo ""
echo "--- Step 6: Call RollXdY WITH Bearer token (should succeed) ---"
AUTH_RESPONSE=$(curl -sf -X POST "$MCP_URL/" \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"jsonrpc":"2.0","id":4,"method":"tools/call","params":{"name":"RollXdY","arguments":{"x":3,"y":6}}}')
echo "  Response: $AUTH_RESPONSE"

if echo "$AUTH_RESPONSE" | grep -q '"rolls"'; then
  check "RollXdY with valid token returns dice results" "PASS"
elif echo "$AUTH_RESPONSE" | jq -e '.result' >/dev/null 2>&1; then
  check "RollXdY with valid token returns dice results" "PASS"
else
  check "RollXdY with valid token returns dice results" "unexpected response"
fi

# Step 7: Check PRM metadata
echo ""
echo "--- Step 7: Check Protected Resource Metadata ---"
PRM_RESPONSE=$(curl -sf "$MCP_URL/.well-known/oauth-protected-resource")
echo "  PRM: $PRM_RESPONSE"

if echo "$PRM_RESPONSE" | jq -e '.scopes_supported[] | select(. == "dice:roll")' >/dev/null 2>&1; then
  check "PRM advertises dice:roll scope" "PASS"
else
  check "PRM advertises dice:roll scope" "dice:roll not in scopes_supported"
fi

# Summary
echo ""
echo "=== Results: $PASS passed, $FAIL failed ==="
if [ "$FAIL" -gt 0 ]; then
  exit 1
fi
