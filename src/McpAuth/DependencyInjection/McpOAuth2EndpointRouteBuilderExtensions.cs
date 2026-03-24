#if NET9_0_OR_GREATER
using System.IO;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;

namespace McpAuth.DependencyInjection;

/// <summary>
/// Extension methods for configuring MCP OAuth2 middleware on a WebApplication.
/// </summary>
public static class McpOAuth2EndpointRouteBuilderExtensions
{
    /// <summary>
    /// Wires authentication/authorization middleware and injects registration_endpoint
    /// into PRM responses (RFC 7591 compliance).
    /// </summary>
    /// <param name="app">The WebApplication instance.</param>
    /// <returns>The same WebApplication for fluent chaining.</returns>
    public static WebApplication UseMcpOAuth2(this WebApplication app)
    {
        var options = app.Services.GetRequiredService<McpAuthOptions>();
        var authServerUrl = options.AuthServerUrl;

        // Middleware to inject registration_endpoint into PRM responses
        app.Use(async (context, next) =>
        {
            var originalBodyStream = context.Response.Body;

            using var memoryStream = new MemoryStream();
            context.Response.Body = memoryStream;

            await next();

            // Check if this is a PRM endpoint response
            if (context.Request.Path.StartsWithSegments("/.well-known/oauth-protected-resource") &&
                context.Response.StatusCode == 200 &&
                context.Response.ContentType?.Contains("application/json") == true)
            {
                // Reset stream position to read the response
                memoryStream.Seek(0, SeekOrigin.Begin);
                var responseBody = await new StreamReader(memoryStream).ReadToEndAsync();

                // Parse JSON and inject registration_endpoint
                using var jsonDoc = JsonDocument.Parse(responseBody);
                var root = jsonDoc.RootElement;

                // Build new JSON with registration_endpoint injected
                var newJson = new
                {
                    resource = root.GetProperty("resource").GetString(),
                    authorization_servers = root.GetProperty("authorization_servers").EnumerateArray().Select(e => e.GetString()).ToArray(),
                    registration_endpoint = $"{authServerUrl}/clients-registrations/openid-connect",
                    bearer_methods_supported = root.GetProperty("bearer_methods_supported").EnumerateArray().Select(e => e.GetString()).ToArray(),
                    scopes_supported = root.GetProperty("scopes_supported").EnumerateArray().Select(e => e.GetString()).ToArray()
                };

                // Serialize and write modified response
                var modifiedJson = JsonSerializer.Serialize(newJson, new JsonSerializerOptions { WriteIndented = true });
                var modifiedBytes = Encoding.UTF8.GetBytes(modifiedJson);

                context.Response.ContentLength = modifiedBytes.Length;
                context.Response.Body = originalBodyStream;
                await context.Response.Body.WriteAsync(modifiedBytes, 0, modifiedBytes.Length);
            }
            else
            {
                // Not a PRM response, copy original response
                memoryStream.Seek(0, SeekOrigin.Begin);
                await memoryStream.CopyToAsync(originalBodyStream);
            }
        });

        app.UseAuthentication();
        app.UseAuthorization();
        return app;
    }

    /// <summary>
    /// Placeholder method for API compatibility.
    /// The PRM endpoint modification is handled by middleware in UseMcpOAuth2.
    /// </summary>
    public static WebApplication MapMcpOAuth2Metadata(this WebApplication app) => app;
}
#endif
