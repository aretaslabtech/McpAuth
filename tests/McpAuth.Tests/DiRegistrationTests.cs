using McpAuth;
using McpAuth.Authorization;
using McpAuth.Dcr;
using McpAuth.DependencyInjection;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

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
    public void AddMcpOAuth2_WithNullAudience_DoesNotThrow()
    {
        var services = new ServiceCollection();

        var exception = Record.Exception(() =>
            services.AddMcpOAuth2(options =>
            {
                options.AuthServerUrl = "http://localhost:8080/realms/master";
            }));

        Assert.Null(exception);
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

    [Fact]
    [Trait("Category", "Phase3")]
    public void AddMcpOAuth2_RegistersMcpAuthOptions_AsSingleton()
    {
        var services = new ServiceCollection();

        services.AddMcpOAuth2(options =>
        {
            options.AuthServerUrl = "http://localhost:8080/realms/master";
            options.Audience = "test-client";
        });

        var descriptor = services.FirstOrDefault(s =>
            s.ServiceType == typeof(McpAuthOptions));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Singleton, descriptor!.Lifetime);
    }

    [Fact]
    [Trait("Category", "Phase3")]
    public void AddMcpOAuth2_RegistersIMcpAuthContext_AsScoped()
    {
        var services = new ServiceCollection();

        services.AddMcpOAuth2(options =>
        {
            options.AuthServerUrl = "http://localhost:8080/realms/master";
            options.Audience = "test-client";
        });

        var descriptor = services.FirstOrDefault(s =>
            s.ServiceType == typeof(IMcpAuthContext));
        Assert.NotNull(descriptor);
        Assert.Equal(ServiceLifetime.Scoped, descriptor!.Lifetime);
    }

    [Fact]
    [Trait("Category", "Phase3")]
    public void AddMcpOAuth2_WithNullAudience_RegistersDcrHostedService()
    {
        var services = new ServiceCollection();

        services.AddMcpOAuth2(options =>
        {
            options.AuthServerUrl = "http://localhost:8080/realms/master";
            // Audience intentionally not set -- DCR should be registered
        });

        var descriptor = services.FirstOrDefault(s =>
            s.ImplementationType == typeof(DcrHostedService));
        Assert.NotNull(descriptor);
    }

    [Fact]
    [Trait("Category", "Phase3")]
    public void AddMcpOAuth2_WithAudience_DoesNotRegisterDcrHostedService()
    {
        var services = new ServiceCollection();

        services.AddMcpOAuth2(options =>
        {
            options.AuthServerUrl = "http://localhost:8080/realms/master";
            options.Audience = "test-client";
        });

        var descriptor = services.FirstOrDefault(s =>
            s.ImplementationType == typeof(DcrHostedService));
        Assert.Null(descriptor);
    }

    [Fact]
    [Trait("Category", "Phase3")]
    public void AddMcpOAuth2_WithNullAudience_RegistersDcrPersistence()
    {
        var services = new ServiceCollection();

        services.AddMcpOAuth2(options =>
        {
            options.AuthServerUrl = "http://localhost:8080/realms/master";
        });

        var descriptor = services.FirstOrDefault(s =>
            s.ServiceType == typeof(DcrPersistence));
        Assert.NotNull(descriptor);
    }

    [Fact]
    [Trait("Category", "Phase3")]
    public void AddMcpOAuth2_WithNullAudience_RegistersDcrClient()
    {
        var services = new ServiceCollection();

        services.AddMcpOAuth2(options =>
        {
            options.AuthServerUrl = "http://localhost:8080/realms/master";
        });

        var descriptor = services.FirstOrDefault(s =>
            s.ServiceType == typeof(DcrClient));
        Assert.NotNull(descriptor);
    }
}
