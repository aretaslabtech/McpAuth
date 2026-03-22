#if NET9_0_OR_GREATER
namespace McpAuth;

/// <summary>
/// Configuration options for MCP OAuth2 authentication.
/// AuthServerUrl is required. Audience is optional -- when null, DCR will obtain it automatically at startup.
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
    /// When null, DCR will register a client at startup and set this automatically.
    /// Tokens without this audience are rejected once set.
    /// </summary>
    public string? Audience { get; set; }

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
    /// Validates that required options are configured at DI registration time.
    /// Throws InvalidOperationException if AuthServerUrl is null/empty/whitespace.
    /// Audience is optional at registration time (DCR fills it at startup).
    /// </summary>
    public void Validate()
    {
        if (string.IsNullOrWhiteSpace(AuthServerUrl))
            throw new InvalidOperationException("McpAuthOptions.AuthServerUrl is required.");
    }

    /// <summary>
    /// Validates that all options required for token validation are set.
    /// Called by DcrHostedService after setting Audience from DCR.
    /// </summary>
    internal void ValidateForTokenValidation()
    {
        Validate();
        if (string.IsNullOrWhiteSpace(Audience))
            throw new InvalidOperationException("McpAuthOptions.Audience is required for token validation. DCR may have failed to set it.");
    }
}
#endif
