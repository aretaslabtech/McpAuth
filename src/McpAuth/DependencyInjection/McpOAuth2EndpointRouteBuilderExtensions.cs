#if NET9_0_OR_GREATER
using Microsoft.AspNetCore.Builder;

namespace McpAuth.DependencyInjection;

/// <summary>
/// Extension methods for configuring MCP OAuth2 middleware on a WebApplication.
/// </summary>
public static class McpOAuth2EndpointRouteBuilderExtensions
{
    /// <summary>
    /// Wires UseAuthentication() and UseAuthorization() middleware into the pipeline.
    /// The MCP auth handler (registered by AddMcpOAuth2) automatically serves
    /// /.well-known/oauth-protected-resource -- no explicit endpoint mapping needed.
    /// </summary>
    /// <param name="app">The WebApplication instance.</param>
    /// <returns>The same WebApplication for fluent chaining.</returns>
    public static WebApplication MapMcpOAuth2Metadata(this WebApplication app)
    {
        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }
}
#endif
