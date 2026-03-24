#if NET9_0_OR_GREATER
using McpAuth.Authorization;
using McpAuth.Dcr;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Http;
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
    /// Registers JWT Bearer authentication, MCP challenge scheme, authorization services,
    /// per-tool authorization filter, and optionally DCR services for an MCP server.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configureOptions">Action to configure McpAuthOptions (AuthServerUrl is required; Audience is optional -- when null, DCR fills it at startup).</param>
    /// <returns>An IMcpOAuth2Builder for fluent extension chaining.</returns>
    public static IMcpOAuth2Builder AddMcpOAuth2(
        this IServiceCollection services,
        Action<McpAuthOptions> configureOptions)
    {
        var options = new McpAuthOptions();
        configureOptions(options);
        options.Validate();

        // Register options as singleton so DcrHostedService can mutate Audience at startup
        services.AddSingleton(options);

        // Register IHttpContextAccessor so the scoped factory can access HttpContext
        services.AddHttpContextAccessor();

        // Register IMcpAuthContext as scoped -- reads per-request context set by McpAuthorizationFilter via HttpContext.Items
        services.AddScoped<IMcpAuthContext>(sp =>
        {
            var accessor = sp.GetRequiredService<IHttpContextAccessor>();
            return accessor.HttpContext?.Items["McpAuthContext"] as IMcpAuthContext
                ?? new McpAuthContext(null);
        });

        // Register DCR services conditionally (only when Audience is not configured)
        if (string.IsNullOrWhiteSpace(options.Audience))
        {
            services.AddSingleton<DcrPersistence>(sp =>
                new DcrPersistence(AppContext.BaseDirectory));
            services.AddHttpClient<DcrClient>();
            services.AddHostedService<DcrHostedService>();
        }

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
                ValidateLifetime = true,
                ValidateIssuerSigningKey = true,
                ClockSkew = options.ClockSkew,
                AudienceValidator = (audiences, securityToken, parameters) =>
                {
                    // Read Audience from the singleton options (may be set by DCR after startup)
                    var audience = options.Audience;

                    // DCR hasn't completed yet -- reject all tokens
                    if (string.IsNullOrWhiteSpace(audience))
                        return false;

                    // D-09: Reject tokens without aud claim entirely
                    if (audiences == null || !audiences.Any())
                        return false;

                    return audiences.Any(a =>
                        string.Equals(
                            a.TrimEnd('/'),
                            audience.TrimEnd('/'),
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
            // Store the auth server URL for use in the event handler
            var authServerUrl = options.AuthServerUrl;

            // Set basic ResourceMetadata - the MCP package will serve this
            mcpOptions.ResourceMetadata = new()
            {
                Resource = options.ServerUrl ?? "http://localhost",
                AuthorizationServers = { authServerUrl },
                ScopesSupported = options.ScopesSupported ?? ["mcp:tools"]
            };

            // Use OnResourceMetadataRequest event to modify the JSON response
            // This event is called before serializing the metadata
            mcpOptions.Events.OnResourceMetadataRequest = context =>
            {
                // Store registration_endpoint in HttpContext.Items for later use
                context.HttpContext.Items["__McpRegistrationEndpoint"] = $"{authServerUrl}/clients-registrations/openid-connect";
                return Task.CompletedTask;
            };
        });

        services.AddAuthorization();

        return new McpOAuth2Builder(services);
    }
}
#endif
