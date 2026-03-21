#if NET9_0_OR_GREATER
namespace McpAuth;

/// <summary>
/// Configuration options for MCP OAuth2 authentication.
/// Only AuthServerUrl and Audience are required; all other properties have defaults.
/// </summary>
public class McpAuthOptions
{
    /// <summary>
    /// Base URL of the Keycloak realm (e.g., "http://localhost:8080/realms/master").
    /// Used as JWT Authority for OIDC discovery and as the authorization_server in PRM.
    /// </summary>
    public string AuthServerUrl { get; set; } = null!;

    /// <summary>
    /// Expected audience claim in JWT tokens. Typically the client_id from DCR.
    /// Tokens without this audience are rejected.
    /// </summary>
    public string Audience { get; set; } = null!;

    /// <summary>
    /// URL of this MCP server. Used in Protected Resource Metadata.
    /// </summary>
    public string? ServerUrl { get; set; }

    /// <summary>
    /// Clock skew tolerance for token expiration validation.
    /// Default: 1 minute (overrides .NET's 5-minute default).
    /// </summary>
    public TimeSpan ClockSkew { get; set; } = TimeSpan.FromMinutes(1);

    /// <summary>
    /// Interval for automatic JWKS key refresh.
    /// Delegates to JwtBearerOptions.AutomaticRefreshInterval.
    /// Default: null (uses JWT Bearer handler default of 24 hours).
    /// </summary>
    public TimeSpan? JwksCacheInterval { get; set; }

    /// <summary>
    /// OAuth scopes supported by this server.
    /// Default: ["mcp:tools"]
    /// </summary>
    public List<string> ScopesSupported { get; set; } = ["mcp:tools"];

    /// <summary>
    /// Whether to require HTTPS for metadata endpoints.
    /// Default: false for dev, should be true in production.
    /// </summary>
    public bool RequireHttpsMetadata { get; set; } = false;

    /// <summary>
    /// Validates that required options are configured.
    /// Throws InvalidOperationException if AuthServerUrl or Audience is null/empty/whitespace.
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(AuthServerUrl))
            throw new InvalidOperationException("McpAuthOptions.AuthServerUrl is required.");
        if (string.IsNullOrWhiteSpace(Audience))
            throw new InvalidOperationException("McpAuthOptions.Audience is required.");
    }
}
#endif
