#if NET9_0_OR_GREATER
using System.Security.Claims;

namespace McpAuth.Authorization;

/// <summary>
/// Provides access to the authenticated caller's identity and claims within an MCP tool method.
/// Injected as a tool method parameter via DI when registered as a scoped service.
/// </summary>
public interface IMcpAuthContext
{
    /// <summary>JWT "sub" claim -- the unique identifier of the authenticated user.</summary>
    string? Subject { get; }

    /// <summary>OAuth scopes from the "scope" claim, split by space.</summary>
    IReadOnlyList<string> Scopes { get; }

    /// <summary>JWT "email" claim.</summary>
    string? Email { get; }

    /// <summary>JWT "preferred_username" claim (Keycloak/OIDC standard).</summary>
    string? PreferredUsername { get; }

    /// <summary>Keycloak realm roles extracted from the "realm_access" claim JSON.</summary>
    IReadOnlyList<string> RealmRoles { get; }

    /// <summary>All claims from the authenticated principal.</summary>
    IEnumerable<Claim> Claims { get; }

    /// <summary>Whether the caller presented a valid, authenticated identity.</summary>
    bool IsAuthenticated { get; }

    /// <summary>
    /// Checks whether the token contains a specific scope (case-insensitive).
    /// </summary>
    bool HasScope(string scope);
}
#endif
