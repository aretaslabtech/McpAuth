# Keycloak Setup: auth.aretaslab.tech

Complete provisioning runbook for deploying Keycloak on the VPS, exposing it via Cloudflare Tunnel, and configuring the `mcp-dice` realm with anonymous Dynamic Client Registration (DCR).

## 1. Prerequisites

- VPS with Docker Engine + Docker Compose v2 installed
- Cloudflare Tunnel (`cloudflared`) already running on the VPS
- Access to Cloudflare Zero Trust dashboard
- `curl` and `jq` installed on the VPS

## 2. Directory Setup on VPS

Create the deployment directory structure:

```bash
mkdir -p /Aretaslab/keycloack/data
cd /Aretaslab/keycloack
```

Copy the docker-compose file from the repo:

```bash
cp /path/to/repo/deploy/keycloak/docker-compose.yml /Aretaslab/keycloack/docker-compose.yml
```

Create `.env` from the example and set a strong admin password:

```bash
cp /path/to/repo/deploy/keycloak/.env.example /Aretaslab/keycloack/.env
# Edit .env -- set a strong admin password
nano .env
```

> **Important:** `KC_BOOTSTRAP_ADMIN_USERNAME` and `KC_BOOTSTRAP_ADMIN_PASSWORD` only create the admin user on FIRST startup. If you need to change the password after first boot, use the Admin Console or Admin API. Set the right password before the first `docker compose up`.

## 3. Start Keycloak

```bash
cd /Aretaslab/keycloack
docker compose up -d
```

Wait for startup (~30 seconds) and verify:

```bash
docker compose logs -f
# Watch for: "Listening on: http://0.0.0.0:8080"
# Press Ctrl+C to exit logs
```

## 4. Configure Cloudflare Tunnel

This is a one-time portal step (no config file to commit):

1. Go to **Cloudflare Zero Trust dashboard** > **Networks** > **Tunnels**
2. Select the VPS tunnel
3. Add a public hostname:
   - **Subdomain:** `auth`
   - **Domain:** `aretaslab.tech`
   - **Service:** `http://localhost:8080`
4. Save

## 5. Verify Keycloak is Accessible

```bash
curl -sf "https://auth.aretaslab.tech/realms/master/.well-known/openid-configuration" | jq .issuer
# Expected: "https://auth.aretaslab.tech/realms/master"
```

If the output shows `http://localhost:8080` instead of `https://auth.aretaslab.tech`, the `KC_HOSTNAME` environment variable is not set correctly. Check `docker-compose.yml` and restart:

```bash
docker compose down && docker compose up -d
```

## 6. Provision Realm mcp-dice

### Step 6.1: Get Admin Token

```bash
ADMIN_TOKEN=$(curl -s -X POST \
  "https://auth.aretaslab.tech/realms/master/protocol/openid-connect/token" \
  -d "client_id=admin-cli" \
  -d "username=admin" \
  -d "password=YOUR_ADMIN_PASSWORD" \
  -d "grant_type=password" \
  | jq -r '.access_token')

echo $ADMIN_TOKEN | head -c 20  # Verify it's not empty/null
```

> **Note:** Admin tokens expire quickly (~60 seconds). If you get 403 errors in subsequent steps, re-run this step to get a fresh token.

### Step 6.2: Create Realm `mcp-dice`

```bash
curl -s -X POST \
  "https://auth.aretaslab.tech/admin/realms" \
  -H "Authorization: Bearer $ADMIN_TOKEN" \
  -H "Content-Type: application/json" \
  -d '{
    "realm": "mcp-dice",
    "enabled": true,
    "registrationAllowed": false
  }'
# No output on success (HTTP 201)
```

### Step 6.3: Remove "Trusted Hosts" Policy from mcp-dice

New realms also create default registration policies including "Trusted Hosts". This must be deleted on the `mcp-dice` realm to enable anonymous DCR:

```bash
POLICY_ID=$(curl -s \
  -H "Authorization: Bearer $ADMIN_TOKEN" \
  "https://auth.aretaslab.tech/admin/realms/mcp-dice/components?type=org.keycloak.services.clientregistration.policy.ClientRegistrationPolicy" \
  | jq -r '.[] | select(.name=="Trusted Hosts" and .subType=="anonymous") | .id')

echo "Deleting Trusted Hosts policy: $POLICY_ID"

curl -s -X DELETE \
  -H "Authorization: Bearer $ADMIN_TOKEN" \
  "https://auth.aretaslab.tech/admin/realms/mcp-dice/components/$POLICY_ID"
```

> **Important:** This targets `mcp-dice`, not `master`. Each realm has its own "Trusted Hosts" policy.

## 7. Acceptance Checks

### Check 1: OIDC Discovery Exposes registration_endpoint

```bash
curl -sf "https://auth.aretaslab.tech/realms/mcp-dice/.well-known/openid-configuration" \
  | jq .registration_endpoint
# Expected: "https://auth.aretaslab.tech/realms/mcp-dice/clients-registrations/openid-connect"
```

### Check 2: Anonymous DCR Returns HTTP 201

```bash
HTTP_CODE=$(curl -s -o /dev/null -w '%{http_code}' -X POST \
  "https://auth.aretaslab.tech/realms/mcp-dice/clients-registrations/openid-connect" \
  -H "Content-Type: application/json" \
  -d '{
    "client_name": "Smoke Test Client",
    "redirect_uris": ["http://localhost:3000/callback"],
    "grant_types": ["authorization_code"],
    "response_types": ["code"],
    "token_endpoint_auth_method": "none"
  }')
echo "DCR response: $HTTP_CODE"
# Expected: 201
```

### Check 3: Data Persists After Restart

```bash
docker compose restart
sleep 15
curl -sf "https://auth.aretaslab.tech/realms/mcp-dice/.well-known/openid-configuration" \
  | jq .registration_endpoint
# Expected: same URL as Check 1 (realm survived restart)
```

## 8. Troubleshooting

| Problem | Cause | Fix |
|---------|-------|-----|
| "Connection refused" on curl | Keycloak not started or port not bound | Check `docker compose ps` and `docker compose logs` |
| OIDC URLs show `localhost:8080` | `KC_HOSTNAME` not set | Fix `docker-compose.yml`, then `docker compose down && docker compose up -d` |
| DCR returns 403 "Policy Trusted Hosts rejected" | Step 6.3 not run or wrong realm | Re-run Step 6.3 on `mcp-dice` realm |
| Admin API returns 403 | Token expired | Re-run Step 6.1 to get a fresh token |
| Permission denied in container logs | `data/` directory not writable by UID 1000 | Run `chmod 777 data/` or `chown 1000:1000 data/` |

## 9. Key URLs for Downstream Phases

```
Issuer URL:         https://auth.aretaslab.tech/realms/mcp-dice
OIDC Discovery:     https://auth.aretaslab.tech/realms/mcp-dice/.well-known/openid-configuration
JWKS URI:           https://auth.aretaslab.tech/realms/mcp-dice/protocol/openid-connect/certs
Token Endpoint:     https://auth.aretaslab.tech/realms/mcp-dice/protocol/openid-connect/token
Authorization:      https://auth.aretaslab.tech/realms/mcp-dice/protocol/openid-connect/auth
DCR Endpoint:       https://auth.aretaslab.tech/realms/mcp-dice/clients-registrations/openid-connect
Admin Console:      https://auth.aretaslab.tech/admin/master/console/
```
