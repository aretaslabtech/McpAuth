#if NET9_0_OR_GREATER
using System.Security.Claims;
using McpAuth.Authorization;

namespace McpAuth.Tests.Authorization;

[Trait("Category", "Phase3")]
public class McpAuthContextTests
{
    [Fact]
    public void Subject_WithSubClaim_ReturnsValue()
    {
        var principal = CreatePrincipal(("sub", "user123"));
        var context = new McpAuthContext(principal);

        Assert.Equal("user123", context.Subject);
    }

    [Fact]
    public void Scopes_WithScopeClaim_ReturnsSplitValues()
    {
        var principal = CreatePrincipal(("scope", "openid dice:roll"));
        var context = new McpAuthContext(principal);

        Assert.Equal(new[] { "openid", "dice:roll" }, context.Scopes);
    }

    [Fact]
    public void HasScope_WhenScopePresent_ReturnsTrue()
    {
        var principal = CreatePrincipal(("scope", "openid dice:roll"));
        var context = new McpAuthContext(principal);

        Assert.True(context.HasScope("dice:roll"));
    }

    [Fact]
    public void HasScope_WhenScopeAbsent_ReturnsFalse()
    {
        var principal = CreatePrincipal(("scope", "openid dice:roll"));
        var context = new McpAuthContext(principal);

        Assert.False(context.HasScope("admin"));
    }

    [Fact]
    public void HasScope_IsCaseInsensitive()
    {
        var principal = CreatePrincipal(("scope", "Dice:Roll"));
        var context = new McpAuthContext(principal);

        Assert.True(context.HasScope("dice:roll"));
    }

    [Fact]
    public void Email_WithEmailClaim_ReturnsValue()
    {
        var principal = CreatePrincipal(("email", "user@example.com"));
        var context = new McpAuthContext(principal);

        Assert.Equal("user@example.com", context.Email);
    }

    [Fact]
    public void PreferredUsername_WithClaim_ReturnsValue()
    {
        var principal = CreatePrincipal(("preferred_username", "johndoe"));
        var context = new McpAuthContext(principal);

        Assert.Equal("johndoe", context.PreferredUsername);
    }

    [Fact]
    public void RealmRoles_WithRealmAccessClaim_ReturnsRoles()
    {
        var principal = CreatePrincipal(("realm_access", "{\"roles\":[\"subscriber\",\"admin\"]}"));
        var context = new McpAuthContext(principal);

        Assert.Equal(new[] { "subscriber", "admin" }, context.RealmRoles);
    }

    [Fact]
    public void RealmRoles_WithMalformedJson_ReturnsEmpty()
    {
        var principal = CreatePrincipal(("realm_access", "not-json"));
        var context = new McpAuthContext(principal);

        Assert.Empty(context.RealmRoles);
    }

    [Fact]
    public void IsAuthenticated_WithAuthenticatedIdentity_ReturnsTrue()
    {
        var principal = CreatePrincipal(("sub", "user123"));
        var context = new McpAuthContext(principal);

        Assert.True(context.IsAuthenticated);
    }

    [Fact]
    public void NullPrincipal_AllPropertiesReturnDefaults()
    {
        var context = new McpAuthContext(null);

        Assert.False(context.IsAuthenticated);
        Assert.Null(context.Subject);
        Assert.Null(context.Email);
        Assert.Null(context.PreferredUsername);
        Assert.Empty(context.Scopes);
        Assert.Empty(context.RealmRoles);
        Assert.Empty(context.Claims);
    }

    [Fact]
    public void McpAuthorizeAttribute_DefaultScopes_IsEmptyArray()
    {
        var attr = new McpAuthorizeAttribute();

        Assert.Empty(attr.Scopes);
    }

    [Fact]
    public void McpAuthorizeAttribute_WithScopes_ContainsAll()
    {
        var attr = new McpAuthorizeAttribute { Scopes = ["dice:roll", "subscriber"] };

        Assert.Contains("dice:roll", attr.Scopes);
        Assert.Contains("subscriber", attr.Scopes);
        Assert.Equal(2, attr.Scopes.Length);
    }

    [Fact]
    public void Claims_WithMultipleClaims_ReturnsAll()
    {
        var principal = CreatePrincipal(("sub", "user123"), ("email", "user@example.com"));
        var context = new McpAuthContext(principal);

        Assert.Contains(context.Claims, c => c.Type == "sub" && c.Value == "user123");
        Assert.Contains(context.Claims, c => c.Type == "email" && c.Value == "user@example.com");
    }

    private static ClaimsPrincipal CreatePrincipal(params (string type, string value)[] claims)
    {
        var identity = new ClaimsIdentity(
            claims.Select(c => new Claim(c.type, c.value)),
            "Bearer");
        return new ClaimsPrincipal(identity);
    }
}
#endif
