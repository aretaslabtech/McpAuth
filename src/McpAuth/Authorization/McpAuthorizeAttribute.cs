#if NET9_0_OR_GREATER
namespace McpAuth.Authorization;

/// <summary>
/// Marks an MCP tool method as requiring authentication.
/// Optionally requires specific OAuth scopes.
/// Enforcement occurs in the MCP SDK tool filter pipeline, not in HTTP middleware.
/// </summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
public class McpAuthorizeAttribute : Attribute
{
    /// <summary>
    /// Required OAuth scopes. All listed scopes must be present in the token.
    /// Empty array means authentication is required but no specific scopes.
    /// </summary>
    public string[] Scopes { get; set; } = [];
}
#endif
