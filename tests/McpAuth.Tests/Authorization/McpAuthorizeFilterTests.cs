#if NET9_0_OR_GREATER
using System.Security.Claims;
using McpAuth.Authorization;
using ModelContextProtocol.Protocol;
using ModelContextProtocol.Server;

namespace McpAuth.Tests.Authorization;

[Trait("Category", "Phase3")]
public class McpAuthorizeFilterTests
{
    private static readonly CallToolResult SuccessResult = new()
    {
        Content = [new TextContentBlock { Text = "success" }]
    };

    [Fact]
    public async Task ProtectedTool_WithoutAuthentication_ReturnsAuthenticationRequired()
    {
        // Arrange: tool with [McpAuthorize], anonymous user
        var filter = McpAuthorizationFilter.Create();
        var handler = filter(SuccessHandler);
        var context = CreateContext(
            mcpAuthorize: new McpAuthorizeAttribute(),
            user: new ClaimsPrincipal(new ClaimsIdentity())); // not authenticated

        // Act
        var result = await handler(context, CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Contains("Authentication required", GetContentText(result));
    }

    [Fact]
    public async Task ProtectedTool_WithAuthentication_NoScopeRequired_DelegatesToNext()
    {
        // Arrange: tool with [McpAuthorize] (no scopes), authenticated user
        var filter = McpAuthorizationFilter.Create();
        var handler = filter(SuccessHandler);
        var context = CreateContext(
            mcpAuthorize: new McpAuthorizeAttribute(),
            user: CreateAuthenticatedUser());

        // Act
        var result = await handler(context, CancellationToken.None);

        // Assert
        Assert.Equal("success", GetContentText(result));
        Assert.Null(result.IsError);
    }

    [Fact]
    public async Task ProtectedTool_WithMatchingScope_DelegatesToNext()
    {
        // Arrange: tool requires dice:roll, token has dice:roll
        var filter = McpAuthorizationFilter.Create();
        var handler = filter(SuccessHandler);
        var context = CreateContext(
            mcpAuthorize: new McpAuthorizeAttribute { Scopes = ["dice:roll"] },
            user: CreateAuthenticatedUser(("scope", "openid dice:roll")));

        // Act
        var result = await handler(context, CancellationToken.None);

        // Assert
        Assert.Equal("success", GetContentText(result));
    }

    [Fact]
    public async Task ProtectedTool_WithMissingScope_ReturnsInsufficientScope()
    {
        // Arrange: tool requires dice:roll, token has only openid
        var filter = McpAuthorizationFilter.Create();
        var handler = filter(SuccessHandler);
        var context = CreateContext(
            mcpAuthorize: new McpAuthorizeAttribute { Scopes = ["dice:roll"] },
            user: CreateAuthenticatedUser(("scope", "openid")));

        // Act
        var result = await handler(context, CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Contains("dice:roll", GetContentText(result));
        Assert.Contains("Insufficient scope", GetContentText(result));
    }

    [Fact]
    public async Task ProtectedTool_WithMultipleMissingScopes_ReportsMissing()
    {
        // Arrange: tool requires dice:roll + subscriber, token has only dice:roll
        var filter = McpAuthorizationFilter.Create();
        var handler = filter(SuccessHandler);
        var context = CreateContext(
            mcpAuthorize: new McpAuthorizeAttribute { Scopes = ["dice:roll", "subscriber"] },
            user: CreateAuthenticatedUser(("scope", "dice:roll")));

        // Act
        var result = await handler(context, CancellationToken.None);

        // Assert
        Assert.True(result.IsError);
        Assert.Contains("subscriber", GetContentText(result));
    }

    [Fact]
    public async Task PublicTool_WithoutToken_DelegatesToNext()
    {
        // Arrange: tool without [McpAuthorize], anonymous user
        var filter = McpAuthorizationFilter.Create();
        var handler = filter(SuccessHandler);
        var context = CreateContext(
            mcpAuthorize: null,
            user: new ClaimsPrincipal(new ClaimsIdentity()));

        // Act
        var result = await handler(context, CancellationToken.None);

        // Assert
        Assert.Equal("success", GetContentText(result));
    }

    [Fact]
    public async Task PublicTool_WithValidToken_DelegatesToNext()
    {
        // Arrange: tool without [McpAuthorize], authenticated user
        var filter = McpAuthorizationFilter.Create();
        var handler = filter(SuccessHandler);
        var context = CreateContext(
            mcpAuthorize: null,
            user: CreateAuthenticatedUser(("sub", "user123"), ("email", "u@example.com")));

        // Act
        var result = await handler(context, CancellationToken.None);

        // Assert
        Assert.Equal("success", GetContentText(result));
    }

    [Fact]
    public async Task Filter_RegistersMcpAuthContextInItems()
    {
        // Arrange
        var filter = McpAuthorizationFilter.Create();
        var handler = filter(SuccessHandler);
        var context = CreateContext(
            mcpAuthorize: null,
            user: CreateAuthenticatedUser(("sub", "user123")));

        // Act
        await handler(context, CancellationToken.None);

        // Assert: IMcpAuthContext should be available via Items
        Assert.True(context.Items.ContainsKey("McpAuthContext"));
        var authContext = context.Items["McpAuthContext"] as IMcpAuthContext;
        Assert.NotNull(authContext);
        Assert.Equal("user123", authContext.Subject);
    }

    // --- Helpers ---

    private static ValueTask<CallToolResult> SuccessHandler(
        RequestContext<CallToolRequestParams> context,
        CancellationToken cancellationToken) =>
        ValueTask.FromResult(SuccessResult);

    private static string GetContentText(CallToolResult result) =>
        result.Content?.OfType<TextContentBlock>().FirstOrDefault()?.Text ?? "";

    private static ClaimsPrincipal CreateAuthenticatedUser(
        params (string type, string value)[] claims)
    {
        var allClaims = claims.Select(c => new Claim(c.type, c.value)).ToList();
        if (!allClaims.Any(c => c.Type == "sub"))
            allClaims.Add(new Claim("sub", "default-user"));
        var identity = new ClaimsIdentity(allClaims, "Bearer");
        return new ClaimsPrincipal(identity);
    }

    private static RequestContext<CallToolRequestParams> CreateContext(
        McpAuthorizeAttribute? mcpAuthorize,
        ClaimsPrincipal user)
    {
        var metadata = new List<object>();
        if (mcpAuthorize is not null)
            metadata.Add(mcpAuthorize);

        var primitive = new TestMcpServerPrimitive(metadata);

        // McpServer is abstract and RequestContext's ctor validates non-null server.
        // Use GetUninitializedObject + set the JsonRpcMessage backing field so that
        // User/Items property setters (which store data in the JsonRpcMessage context) work.
        var context = (RequestContext<CallToolRequestParams>)
            System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(
                typeof(RequestContext<CallToolRequestParams>));

        var msgCtxType = typeof(RequestContext<CallToolRequestParams>).BaseType!;
        var jsonRpcField = msgCtxType.GetField(
            "<JsonRpcMessage>k__BackingField",
            System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)!;
        jsonRpcField.SetValue(context, new JsonRpcRequest { Method = "tools/call" });

        context.Params = new CallToolRequestParams { Name = "test-tool" };
        context.User = user;
        context.MatchedPrimitive = primitive;

        return context;
    }

    /// <summary>
    /// Test double for IMcpServerPrimitive that returns custom metadata.
    /// </summary>
    private class TestMcpServerPrimitive : IMcpServerPrimitive
    {
        private readonly IReadOnlyList<object> _metadata;

        public TestMcpServerPrimitive(IReadOnlyList<object> metadata)
        {
            _metadata = metadata;
        }

        public string Id => "test-tool";
        public IReadOnlyList<object> Metadata => _metadata;
    }
}
#endif
