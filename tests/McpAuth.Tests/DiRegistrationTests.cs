using McpAuth;
using McpAuth.DependencyInjection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;

namespace McpAuth.Tests;

[Trait("Category", "Phase2")]
public class DiRegistrationTests
{
    [Fact]
    public void AddMcpOAuth2_WithValidOptions_DoesNotThrow()
    {
        var services = new ServiceCollection();

        var exception = Record.Exception(() =>
            services.AddMcpOAuth2(options =>
            {
                options.AuthServerUrl = "http://localhost:8080/realms/master";
                options.Audience = "test-client";
            }));

        Assert.Null(exception);
    }

    [Fact]
    public void AddMcpOAuth2_WithNullAuthServerUrl_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();

        var ex = Assert.Throws<InvalidOperationException>(() =>
            services.AddMcpOAuth2(options =>
            {
                options.Audience = "test-client";
            }));

        Assert.Contains("AuthServerUrl is required", ex.Message);
    }

    [Fact]
    public void AddMcpOAuth2_WithNullAudience_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();

        var ex = Assert.Throws<InvalidOperationException>(() =>
            services.AddMcpOAuth2(options =>
            {
                options.AuthServerUrl = "http://localhost:8080/realms/master";
            }));

        Assert.Contains("Audience is required", ex.Message);
    }

    [Fact]
    public void AddMcpOAuth2_WithEmptyAuthServerUrl_ThrowsInvalidOperationException()
    {
        var services = new ServiceCollection();

        var ex = Assert.Throws<InvalidOperationException>(() =>
            services.AddMcpOAuth2(options =>
            {
                options.AuthServerUrl = "";
                options.Audience = "test-client";
            }));

        Assert.Contains("AuthServerUrl is required", ex.Message);
    }

    [Fact]
    public void AddMcpOAuth2_ReturnsIMcpOAuth2Builder()
    {
        var services = new ServiceCollection();

        var builder = services.AddMcpOAuth2(options =>
        {
            options.AuthServerUrl = "http://localhost:8080/realms/master";
            options.Audience = "test-client";
        });

        Assert.NotNull(builder);
        Assert.IsAssignableFrom<IMcpOAuth2Builder>(builder);
    }

    [Fact]
    public void AddMcpOAuth2_RegistersAuthenticationServices()
    {
        var services = new ServiceCollection();

        services.AddMcpOAuth2(options =>
        {
            options.AuthServerUrl = "http://localhost:8080/realms/master";
            options.Audience = "test-client";
        });

        // Verify IAuthenticationSchemeProvider is registered (proves AddAuthentication was called)
        var descriptor = services.FirstOrDefault(s =>
            s.ServiceType == typeof(IAuthenticationSchemeProvider));
        Assert.NotNull(descriptor);
    }
}
