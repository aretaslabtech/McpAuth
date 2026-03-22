#if NET9_0_OR_GREATER
using System.Security.Claims;
using System.Text.Json;

namespace McpAuth.Authorization;

/// <summary>
/// Implementation of <see cref="IMcpAuthContext"/> hydrated from a <see cref="ClaimsPrincipal"/>.
/// Parses standard JWT claims and Keycloak-specific nested claims (realm_access).
/// </summary>
internal class McpAuthContext : IMcpAuthContext
{
    private readonly ClaimsPrincipal? _principal;
    private readonly Lazy<IReadOnlyList<string>> _scopes;
    private readonly Lazy<IReadOnlyList<string>> _realmRoles;

    public McpAuthContext(ClaimsPrincipal? principal)
    {
        _principal = principal;
        _scopes = new Lazy<IReadOnlyList<string>>(ParseScopes);
        _realmRoles = new Lazy<IReadOnlyList<string>>(ParseRealmRoles);
    }

    public string? Subject => _principal?.FindFirst("sub")?.Value;

    public IReadOnlyList<string> Scopes => _scopes.Value;

    public string? Email => _principal?.FindFirst("email")?.Value;

    public string? PreferredUsername => _principal?.FindFirst("preferred_username")?.Value;

    public IReadOnlyList<string> RealmRoles => _realmRoles.Value;

    public IEnumerable<Claim> Claims =>
        _principal?.Claims ?? Enumerable.Empty<Claim>();

    public bool IsAuthenticated =>
        _principal?.Identity?.IsAuthenticated ?? false;

    public bool HasScope(string scope) =>
        Scopes.Contains(scope, StringComparer.OrdinalIgnoreCase);

    private IReadOnlyList<string> ParseScopes()
    {
        var scopeClaim = _principal?.FindFirst("scope")?.Value;
        if (string.IsNullOrWhiteSpace(scopeClaim))
            return Array.Empty<string>();

        return scopeClaim.Split(' ', StringSplitOptions.RemoveEmptyEntries);
    }

    private IReadOnlyList<string> ParseRealmRoles()
    {
        var realmAccessClaim = _principal?.FindFirst("realm_access")?.Value;
        if (string.IsNullOrWhiteSpace(realmAccessClaim))
            return Array.Empty<string>();

        try
        {
            using var doc = JsonDocument.Parse(realmAccessClaim);
            if (doc.RootElement.TryGetProperty("roles", out var rolesElement)
                && rolesElement.ValueKind == JsonValueKind.Array)
            {
                return rolesElement.EnumerateArray()
                    .Where(e => e.ValueKind == JsonValueKind.String)
                    .Select(e => e.GetString()!)
                    .ToArray();
            }
        }
        catch (JsonException)
        {
            // Malformed realm_access claim -- return empty
        }

        return Array.Empty<string>();
    }
}
#endif
