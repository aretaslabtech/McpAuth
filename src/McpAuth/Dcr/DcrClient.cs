#if NET9_0_OR_GREATER
using System.Net.Http.Json;
using System.Text.Json;

namespace McpAuth.Dcr;

/// <summary>
/// HTTP client for RFC 7591 Dynamic Client Registration against Keycloak.
/// </summary>
internal class DcrClient
{
    private readonly HttpClient _httpClient;

    /// <summary>
    /// Creates a new DcrClient.
    /// </summary>
    /// <param name="httpClient">HttpClient to use for the registration POST request.</param>
    public DcrClient(HttpClient httpClient)
    {
        _httpClient = httpClient;
    }

    /// <summary>
    /// Registers a new OAuth2 client via RFC 7591 Dynamic Client Registration.
    /// </summary>
    /// <param name="registrationEndpoint">The DCR endpoint URL (from OIDC discovery).</param>
    /// <param name="clientName">Human-readable name for the client.</param>
    /// <param name="serverUrl">Base URL of this MCP server (used for redirect_uris).</param>
    /// <returns>The registration response containing client_id and other metadata.</returns>
    /// <exception cref="InvalidOperationException">Thrown when the registration endpoint returns a non-201 status code.</exception>
    public async Task<DcrResponse> RegisterAsync(string registrationEndpoint, string clientName, string serverUrl)
    {
        var requestBody = new
        {
            client_name = clientName,
            redirect_uris = new[] { serverUrl.TrimEnd('/') + "/callback" },
            grant_types = new[] { "authorization_code" },
            response_types = new[] { "code" },
            token_endpoint_auth_method = "none"
        };

        var response = await _httpClient.PostAsJsonAsync(registrationEndpoint, requestBody);

        if (response.StatusCode != System.Net.HttpStatusCode.Created)
        {
            var responseBody = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException(
                $"DCR registration failed with status {(int)response.StatusCode}. Response: {responseBody}");
        }

        var result = await response.Content.ReadFromJsonAsync<DcrResponse>();
        return result ?? throw new InvalidOperationException("DCR response deserialized to null.");
    }
}
#endif
