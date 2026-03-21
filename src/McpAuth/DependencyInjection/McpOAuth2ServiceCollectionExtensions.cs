#if NET9_0_OR_GREATER
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using ModelContextProtocol.AspNetCore.Authentication;

namespace McpAuth.DependencyInjection;

/// <summary>
/// Extension methods for registering MCP OAuth2 authentication services.
/// </summary>
public static class McpOAuth2ServiceCollectionExtensions
{
    /// <summary>
    /// Registers JWT Bearer authentication, MCP challenge scheme, and authorization services
    /// for an MCP server in a single DI call.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configureOptions">Action to configure McpAuthOptions (AuthServerUrl and Audience are required).</param>
    /// <returns>An IMcpOAuth2Builder for fluent extension chaining.</returns>
    public static IMcpOAuth2Builder AddMcpOAuth2(
        this IServiceCollection services,
        Action<McpAuthOptions> configureOptions)
    {
        var options = new McpAuthOptions();
        configureOptions(options);
        options.Validate();

        services.AddAuthentication(authOptions =>
        {
            authOptions.DefaultChallengeScheme = McpAuthenticationDefaults.AuthenticationScheme;
            authOptions.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
        })
        .AddJwtBearer(jwtOptions =>
        {
            jwtOptions.Authority = options.AuthServerUrl;
            jwtOptions.RequireHttpsMetadata = options.RequireHttpsMetadata;
            jwtOptions.TokenValidationParameters = new TokenValidationParameters
            {
                ValidateIssuer = true,
                ValidIssuer = options.AuthServerUrl,
                ValidateAudience = true,
                ValidAudience = options.Audience,
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ClockSkew = options.ClockSkew,
                AudienceValidator = (audiences, securityToken, parameters) =>
                {
                    // D-09: Reject tokens without aud claim entirely
                    if (audiences == null || !audiences.Any())
                        return false;

                    return audiences.Any(a =>
                        string.Equals(
                            a.TrimEnd('/'),
                            options.Audience.TrimEnd('/'),
                            StringComparison.OrdinalIgnoreCase));
                }
            };

            // D-16: JWKS cache interval delegated to JWT Bearer handler
            if (options.JwksCacheInterval.HasValue)
            {
                jwtOptions.AutomaticRefreshInterval = options.JwksCacheInterval.Value;
            }

            // D-13: Log warning on tokens accepted within ClockSkew margin
            jwtOptions.Events = new JwtBearerEvents
            {
                OnTokenValidated = context =>
                {
                    var token = context.SecurityToken;
                    if (token is not null && token.ValidTo != default && token.ValidTo < DateTime.UtcNow)
                    {
                        var logger = context.HttpContext.RequestServices
                            .GetRequiredService<ILoggerFactory>()
                            .CreateLogger(typeof(McpOAuth2ServiceCollectionExtensions));

                        logger.LogWarning(
                            "Token expired at {ValidTo} but accepted within ClockSkew tolerance of {ClockSkew}",
                            token.ValidTo,
                            options.ClockSkew);
                    }

                    return Task.CompletedTask;
                }
            };
        })
        .AddMcp(mcpOptions =>
        {
            mcpOptions.ResourceMetadata = new()
            {
                Resource = options.ServerUrl ?? "http://localhost",
                AuthorizationServers = { options.AuthServerUrl },
                ScopesSupported = options.ScopesSupported ?? ["mcp:tools"]
            };
        });

        services.AddAuthorization();

        return new McpOAuth2Builder(services);
    }
}
#endif
