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

# Step 3: Initialize anonymous MCP session (for public/unauth tests)
echo ""
echo "--- Step 3: Initialize anonymous MCP session ---"
INIT_HEADERS=$(mktemp)
INIT_RESPONSE=$(curl -sf -D "$INIT_HEADERS" -X POST "$MCP_URL/" \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -d '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26","capabilities":{},"clientInfo":{"name":"e2e-test","version":"1.0"}}}')
SESSION_ID=$(grep -i "mcp-session-id" "$INIT_HEADERS" | tr -d '\r' | awk '{print $2}')
rm -f "$INIT_HEADERS"
echo "  Session ID: ${SESSION_ID:-<none>}"
echo "  Init response: $(echo "$INIT_RESPONSE" | head -c 200)"

if [ -n "$SESSION_ID" ]; then
  curl -sf -X POST "$MCP_URL/" \
    -H "Content-Type: application/json" \
    -H "Accept: application/json, text/event-stream" \
    -H "Mcp-Session-Id: $SESSION_ID" \
    -d '{"jsonrpc":"2.0","method":"notifications/initialized","params":{}}' > /dev/null || true
fi

# Step 4: Call roll_d6 (public, no token)
echo ""
echo "--- Step 4: Call roll_d6 (public, no auth) ---"
D6_RESPONSE=$(curl -sf -X POST "$MCP_URL/" \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  ${SESSION_ID:+-H "Mcp-Session-Id: $SESSION_ID"} \
  -d '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"roll_d6","arguments":{}}}')
echo "  Response: $D6_RESPONSE"

if echo "$D6_RESPONSE" | grep -q '"result"' && ! echo "$D6_RESPONSE" | grep -q '"isError":true'; then
  check "roll_d6 without auth returns result" "PASS"
else
  check "roll_d6 without auth returns result" "unexpected: $D6_RESPONSE"
fi

# Step 5: Call roll_xd_y WITHOUT token (should fail)
echo ""
echo "--- Step 5: Call roll_xd_y WITHOUT auth (should fail) ---"
NOAUTH_RESPONSE=$(curl -sf -X POST "$MCP_URL/" \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  ${SESSION_ID:+-H "Mcp-Session-Id: $SESSION_ID"} \
  -d '{"jsonrpc":"2.0","id":3,"method":"tools/call","params":{"name":"roll_xd_y","arguments":{"x":2,"y":6}}}')
echo "  Response: $NOAUTH_RESPONSE"

if echo "$NOAUTH_RESPONSE" | grep -qi "authentication\|unauthorized\|401\|forbidden"; then
  check "roll_xd_y without auth returns auth error" "PASS"
else
  check "roll_xd_y without auth returns auth error" "did not get auth error: $NOAUTH_RESPONSE"
fi

# Step 6: New authenticated session + call roll_xd_y WITH valid token (should succeed)
# A new session is required: the MCP SDK enforces user consistency within a session,
# so we cannot reuse the anonymous session for an authenticated call.
echo ""
echo "--- Step 6: Call roll_xd_y WITH Bearer token (new authenticated session) ---"
AUTH_INIT_HEADERS=$(mktemp)
curl -sf -D "$AUTH_INIT_HEADERS" -X POST "$MCP_URL/" \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -H "Authorization: Bearer $TOKEN" \
  -d '{"jsonrpc":"2.0","id":1,"method":"initialize","params":{"protocolVersion":"2025-03-26","capabilities":{},"clientInfo":{"name":"e2e-auth","version":"1.0"}}}' > /dev/null
AUTH_SESSION_ID=$(grep -i "mcp-session-id" "$AUTH_INIT_HEADERS" | tr -d '\r' | awk '{print $2}')
rm -f "$AUTH_INIT_HEADERS"
echo "  Auth session ID: ${AUTH_SESSION_ID:-<none>}"

if [ -n "$AUTH_SESSION_ID" ]; then
  curl -sf -X POST "$MCP_URL/" \
    -H "Content-Type: application/json" \
    -H "Accept: application/json, text/event-stream" \
    -H "Authorization: Bearer $TOKEN" \
    -H "Mcp-Session-Id: $AUTH_SESSION_ID" \
    -d '{"jsonrpc":"2.0","method":"notifications/initialized","params":{}}' > /dev/null || true
fi

AUTH_RESPONSE=$(curl -sf -X POST "$MCP_URL/" \
  -H "Content-Type: application/json" \
  -H "Accept: application/json, text/event-stream" \
  -H "Authorization: Bearer $TOKEN" \
  ${AUTH_SESSION_ID:+-H "Mcp-Session-Id: $AUTH_SESSION_ID"} \
  -d '{"jsonrpc":"2.0","id":2,"method":"tools/call","params":{"name":"roll_xd_y","arguments":{"x":3,"y":6}}}')
echo "  Response: $AUTH_RESPONSE"

if echo "$AUTH_RESPONSE" | grep -q '"result"' && ! echo "$AUTH_RESPONSE" | grep -q '"isError":true'; then
  check "roll_xd_y with valid token returns dice results" "PASS"
else
  check "roll_xd_y with valid token returns dice results" "unexpected: $AUTH_RESPONSE"
fi

# Step 7: Check PRM metadata
echo ""
echo "--- Step 7: Check Protected Resource Metadata ---"
PRM_RESPONSE=$(curl -sf "$MCP_URL/.well-known/oauth-protected-resource")
echo "  PRM: $PRM_RESPONSE"

if echo "$PRM_RESPONSE" | grep -q '"dice:roll"'; then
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
