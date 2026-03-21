using Microsoft.AspNetCore.Mvc.Testing;

namespace McpAuth.Tests;

/// <summary>
/// Base class for integration tests using WebApplicationFactory against DiceServer.
/// Keycloak does not need to be running -- the server starts regardless (D-17)
/// and PRM is served by the MCP auth handler independently of Keycloak availability.
/// </summary>
[Trait("Category", "Phase2")]
public abstract class IntegrationTestBase : IClassFixture<WebApplicationFactory<Program>>
{
    protected HttpClient Client { get; }
    protected WebApplicationFactory<Program> Factory { get; }

    protected IntegrationTestBase(WebApplicationFactory<Program> factory)
    {
        Factory = factory.WithWebHostBuilder(builder =>
        {
            builder.ConfigureAppConfiguration((_, config) =>
            {
                // Override auth settings for test isolation
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["McpAuth:AuthServerUrl"] = "http://localhost:8080/realms/test",
                    ["McpAuth:Audience"] = "test-client",
                    ["McpAuth:ServerUrl"] = "http://localhost:3000"
                });
            });
        });
        Client = Factory.CreateClient();
    }
}
