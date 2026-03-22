#if NET9_0_OR_GREATER
using System.Text.Json.Serialization;

namespace McpAuth.Dcr;

/// <summary>
/// DTO for RFC 7591 Dynamic Client Registration response from Keycloak.
/// Also used for local JSON file persistence of registered client data.
/// </summary>
public class DcrResponse
{
    [JsonPropertyName("client_id")]
    public string ClientId { get; set; } = null!;

    [JsonPropertyName("client_name")]
    public string? ClientName { get; set; }

    [JsonPropertyName("registration_access_token")]
    public string? RegistrationAccessToken { get; set; }

    [JsonPropertyName("redirect_uris")]
    public List<string>? RedirectUris { get; set; }

    [JsonPropertyName("registered_at")]
    public DateTimeOffset? RegisteredAt { get; set; }

    [JsonPropertyName("auth_server_url")]
    public string? AuthServerUrl { get; set; }
}
#endif
