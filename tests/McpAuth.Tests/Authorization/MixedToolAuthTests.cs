using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using McpAuth.Authorization;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace McpAuth.Tests.Authorization;

[Trait("Category", "Phase3")]
public class MixedToolAuthTests : IntegrationTestBase
{
    public MixedToolAuthTests(WebApplicationFactory<Program> factory)
        : base(factory) { }

    [Fact]
    public async Task UnauthenticatedMcpRequest_IsNotRejectedAtHttpLevel()
    {
        // POST a valid JSON-RPC tools/list request without a Bearer token.
        // Since RequireAuthorization() is removed, the MCP handler should process it
        // and return a valid response (not HTTP 401).
        var content = new StringContent(
            """{"jsonrpc":"2.0","method":"tools/list","id":1}""",
            System.Text.Encoding.UTF8, "application/json");

        var response = await Client.PostAsync("/", content);

        Assert.NotEqual(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PrmEndpoint_StillReturns200WithAuthorizationServers()
    {
        // GET /.well-known/oauth-protected-resource should still work (regression check)
        var response = await Client.GetAsync("/.well-known/oauth-protected-resource");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonDocument>();
        Assert.NotNull(json);
        Assert.True(json!.RootElement.TryGetProperty("authorization_servers", out var servers));
        Assert.Equal(JsonValueKind.Array, servers.ValueKind);
        Assert.True(servers.GetArrayLength() > 0);
    }

    [Fact]
    public void IMcpAuthContext_IsResolvableFromDi()
    {
        // IMcpAuthContext should be registered as a scoped service
        using var scope = Factory.Services.CreateScope();
        var authContext = scope.ServiceProvider.GetService<IMcpAuthContext>();

        Assert.NotNull(authContext);
        // Default context (no principal) should not be authenticated
        Assert.False(authContext!.IsAuthenticated);
    }
}
