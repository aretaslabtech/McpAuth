# DCR Fallback: Manual Client Registration

If automatic DCR is not available (e.g., the auth server does not support RFC 7591
anonymous registration), configure the `Audience` manually.

When `Audience` is configured, the library skips DCR entirely and uses the provided
value for JWT audience validation.

## Option 1: Application Configuration

In `appsettings.json`:

```json
{
  "McpAuth": {
    "AuthServerUrl": "https://auth.example.com/realms/my-realm",
    "Audience": "my-manually-registered-client-id",
    "ServerUrl": "https://my-mcp-server.example.com"
  }
}
```

## Option 2: Code Configuration

In `Program.cs`:

```csharp
builder.Services.AddMcpOAuth2(options =>
{
    options.AuthServerUrl = "https://auth.example.com/realms/my-realm";
    options.Audience = "my-manually-registered-client-id";
    options.ServerUrl = "https://my-mcp-server.example.com";
});
```

## How to Register a Client Manually in Keycloak

1. Open Keycloak Admin Console (e.g., `https://auth.aretaslab.tech/admin`)
2. Select your realm (e.g., `mcp-dice`)
3. Go to **Clients** -> **Create Client**
4. Set **Client ID** (this becomes your `Audience` value)
5. Set **Client Authentication** to **OFF** (public client)
6. Set **Valid Redirect URIs** to your server URL + `/callback` (e.g., `http://localhost:3000/callback`)
7. Save

## Behavior Summary

| Audience configured? | DCR at startup? | Token validation |
|---------------------|-----------------|------------------|
| Yes (non-null)      | Skipped         | Uses configured Audience |
| No (null)           | Automatic       | Uses client_id from DCR response |
| No + DCR fails      | Startup fails   | N/A (server does not start) |

## Persisted DCR State

When DCR succeeds, the `client_id` is persisted to `mcp-oauth-client.json` in the
application's base directory. On subsequent restarts, the persisted value is used
without re-registering. Delete this file to force re-registration.
