using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace McpAuth.Tests;

[Trait("Category", "Phase2")]
public class ProtectedResourceMetadataTests : IntegrationTestBase
{
    public ProtectedResourceMetadataTests(WebApplicationFactory<Program> factory)
        : base(factory) { }

    [Fact]
    public async Task GetPrm_Returns200()
    {
        var response = await Client.GetAsync("/.well-known/oauth-protected-resource");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task GetPrm_ReturnsJson()
    {
        var response = await Client.GetAsync("/.well-known/oauth-protected-resource");

        Assert.Equal("application/json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task GetPrm_ContainsAuthorizationServers()
    {
        var response = await Client.GetAsync("/.well-known/oauth-protected-resource");
        var json = await response.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(json);

        Assert.True(doc.RootElement.TryGetProperty("authorization_servers", out var servers));
        Assert.Equal(JsonValueKind.Array, servers.ValueKind);

        var serverUrls = servers.EnumerateArray().Select(s => s.GetString()).ToList();
        // The default AuthServerUrl from DiceServer Program.cs
        Assert.Contains("https://auth.aretaslab.tech/realms/mcp-dice", serverUrls);
    }

    [Fact]
    public async Task GetPrm_ContainsResource()
    {
        var response = await Client.GetAsync("/.well-known/oauth-protected-resource");
        var json = await response.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(json);

        Assert.True(doc.RootElement.TryGetProperty("resource", out var resource));
        Assert.False(string.IsNullOrWhiteSpace(resource.GetString()));
    }

    [Fact]
    public async Task GetPrm_ContainsRegistrationEndpoint()
    {
        var response = await Client.GetAsync("/.well-known/oauth-protected-resource");
        var json = await response.Content.ReadAsStringAsync();
        var doc = JsonDocument.Parse(json);

        Assert.True(doc.RootElement.TryGetProperty("registration_endpoint", out var regEndpoint));
        var endpoint = regEndpoint.GetString();
        Assert.False(string.IsNullOrWhiteSpace(endpoint));
        Assert.Contains("clients-registrations/openid-connect", endpoint);
    }
}
