#if NET9_0_OR_GREATER
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace McpAuth.Authorization;

/// <summary>
/// Provides a factory method that creates an MCP SDK CallToolFilter delegate
/// for enforcing [McpAuthorize] attribute on MCP tool methods.
///
/// The filter checks the tool's metadata for [McpAuthorize] attributes and:
/// - Rejects unauthenticated calls with "Authentication required" error
/// - Rejects calls with insufficient scopes listing the missing scopes
/// - Allows public tools (without [McpAuthorize]) regardless of authentication state
/// - Hydrates IMcpAuthContext for ALL calls (public and protected) via context.Items
/// </summary>
public static class McpAuthorizationFilter
{
    /// <summary>
    /// Creates a CallToolFilter delegate that enforces [McpAuthorize] authorization.
    /// </summary>
    /// <param name="loggerFactory">Optional logger factory for debug-level auth logging.</param>
    /// <returns>A filter delegate compatible with <c>AddCallToolFilter</c>.</returns>
    public static McpRequestFilter<CallToolRequestParams, CallToolResult>
        Create(ILoggerFactory? loggerFactory = null)
    {
        var logger = loggerFactory?.CreateLogger(typeof(McpAuthorizationFilter));

        return next => async (context, cancellationToken) =>
        {
            var toolName = context.Params?.Name ?? "unknown";

            // 1. Check if tool has [McpAuthorize] via context.MatchedPrimitive.Metadata
            var mcpAuthorize = context.MatchedPrimitive?.Metadata
                ?.OfType<McpAuthorizeAttribute>()
                .FirstOrDefault();

            // 2. Hydrate IMcpAuthContext from context.User for ALL calls (public and protected per D-07)
            var authContext = new McpAuthContext(context.User);
            context.Items ??= new Dictionary<string, object?>();
            context.Items["McpAuthContext"] = authContext;

            // 3. If [McpAuthorize] present, enforce authentication and scope checks
            if (mcpAuthorize is not null)
            {
                // 3a. Check authentication (D-15: "sin token" case)
                if (!authContext.IsAuthenticated)
                {
                    logger?.LogDebug("MCP auth: no valid token for tool {Tool}", toolName);
                    return new CallToolResult
                    {
                        Content = [new TextContentBlock
                        {
                            Text = "Authentication required. Provide a valid Bearer token."
                        }],
                        IsError = true
                    };
                }

                // 3b. Check scopes if specified (D-04: log missing scope)
                if (mcpAuthorize.Scopes.Length > 0)
                {
                    var missing = mcpAuthorize.Scopes
                        .Where(s => !authContext.HasScope(s))
                        .ToList();

                    if (missing.Count > 0)
                    {
                        logger?.LogDebug(
                            "MCP auth: insufficient scope for tool {Tool}. Missing: {Missing}",
                            toolName, string.Join(", ", missing));

                        return new CallToolResult
                        {
                            Content = [new TextContentBlock
                            {
                                Text = $"Insufficient scope. Missing: {string.Join(", ", missing)}"
                            }],
                            IsError = true
                        };
                    }
                }
            }

            // 4. Delegate to next filter/tool execution
            return await next(context, cancellationToken);
        };
    }
}
#endif
