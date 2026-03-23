#if NET9_0_OR_GREATER
using System.Text.Json.Serialization;

namespace McpAuth.Dcr;

/// <summary>
/// DTO for RFC 7591 Dynamic Client Registration response from Keycloak.
/// Also used for local JSON file persistence of registered client data.
/// </summary>
public class DcrResponse
{
    /// <summary>
    /// The OAuth 2.0 client identifier issued by the authorization server during registration.
    /// </summary>
    [JsonPropertyName("client_id")]
    public string ClientId { get; set; } = null!;

    /// <summary>
    /// Human-readable name for the client, as registered with the authorization server.
    /// </summary>
    [JsonPropertyName("client_name")]
    public string? ClientName { get; set; }

    /// <summary>
    /// Access token for managing the client registration (read, update, delete).
    /// Issued by Keycloak as part of the DCR response per RFC 7592.
    /// </summary>
    [JsonPropertyName("registration_access_token")]
    public string? RegistrationAccessToken { get; set; }

    /// <summary>
    /// List of redirect URIs registered for this client.
    /// </summary>
    [JsonPropertyName("redirect_uris")]
    public List<string>? RedirectUris { get; set; }

    /// <summary>
    /// Timestamp when the client was registered. Stored locally for diagnostics.
    /// </summary>
    [JsonPropertyName("registered_at")]
    public DateTimeOffset? RegisteredAt { get; set; }

    /// <summary>
    /// Base URL of the authorization server this client was registered with.
    /// Stored locally to detect configuration drift.
    /// </summary>
    [JsonPropertyName("auth_server_url")]
    public string? AuthServerUrl { get; set; }
}
#endif
