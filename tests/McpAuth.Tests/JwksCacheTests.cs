using McpAuth;
using McpAuth.DependencyInjection;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace McpAuth.Tests;

[Trait("Category", "Phase2")]
public class JwksCacheTests
{
    [Fact]
    public void JwksCacheInterval_WhenConfigured_SetsAutomaticRefreshInterval()
    {
        var services = new ServiceCollection();

        services.AddMcpOAuth2(opts =>
        {
            opts.AuthServerUrl = "http://localhost:8080/realms/master";
            opts.Audience = "test";
            opts.JwksCacheInterval = TimeSpan.FromHours(12);
        });

        var provider = services.BuildServiceProvider();
        var optionsMonitor = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>();
        var jwtOptions = optionsMonitor.Get(JwtBearerDefaults.AuthenticationScheme);

        Assert.Equal(TimeSpan.FromHours(12), jwtOptions.AutomaticRefreshInterval);
    }

    [Fact]
    public void JwksCacheInterval_WhenNull_DoesNotOverrideDefault()
    {
        var services = new ServiceCollection();

        services.AddMcpOAuth2(opts =>
        {
            opts.AuthServerUrl = "http://localhost:8080/realms/master";
            opts.Audience = "test";
            // JwksCacheInterval is null by default
        });

        var provider = services.BuildServiceProvider();
        var optionsMonitor = provider.GetRequiredService<IOptionsMonitor<JwtBearerOptions>>();
        var jwtOptions = optionsMonitor.Get(JwtBearerDefaults.AuthenticationScheme);

        // Default AutomaticRefreshInterval for JWT Bearer handler is 24 hours
        Assert.Equal(TimeSpan.FromHours(24), jwtOptions.AutomaticRefreshInterval);
    }
}
