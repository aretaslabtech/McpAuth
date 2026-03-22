using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace McpAuth.Tests;

[Trait("Category", "Phase4")]
public class DiceServerIntegrationTests : IntegrationTestBase
{
    public DiceServerIntegrationTests(WebApplicationFactory<Program> factory)
        : base(factory) { }

    /// <summary>
    /// Sends an MCP JSON-RPC request and returns the raw response body.
    /// MCP Streamable HTTP may return SSE (text/event-stream) or direct JSON.
    /// This helper extracts the JSON-RPC response from either format.
    /// </summary>
    private async Task<(HttpResponseMessage response, string body)> SendMcpRequest(
        string jsonRpc, HttpClient? client = null, string? sessionId = null)
    {
        client ??= Client;
        var request = new HttpRequestMessage(HttpMethod.Post, "/")
        {
            Content = new StringContent(jsonRpc, Encoding.UTF8, "application/json")
        };
        // MCP Streamable HTTP requires Accept header
        request.Headers.Add("Accept", "application/json, text/event-stream");
        if (sessionId is not null)
            request.Headers.Add("Mcp-Session-Id", sessionId);

        var response = await client.SendAsync(request);
        var body = await response.Content.ReadAsStringAsync();
        return (response, body);
    }

    /// <summary>
    /// Sends the MCP initialize request and returns the session ID if present.
    /// </summary>
    private async Task<string?> InitializeSession(HttpClient? client = null)
    {
        var initJson = """{"jsonrpc":"2.0","id":0,"method":"initialize","params":{"protocolVersion":"2025-03-26","capabilities":{},"clientInfo":{"name":"test","version":"1.0"}}}""";
        var (response, body) = await SendMcpRequest(initJson, client);

        // Extract session ID from Mcp-Session-Id response header if present
        string? sessionId = null;
        if (response.Headers.TryGetValues("Mcp-Session-Id", out var values))
            sessionId = values.FirstOrDefault();

        // Send initialized notification
        var notifyJson = """{"jsonrpc":"2.0","method":"notifications/initialized"}""";
        var notifyRequest = new HttpRequestMessage(HttpMethod.Post, "/")
        {
            Content = new StringContent(notifyJson, Encoding.UTF8, "application/json")
        };
        notifyRequest.Headers.Add("Accept", "application/json, text/event-stream");
        if (sessionId is not null)
            notifyRequest.Headers.Add("Mcp-Session-Id", sessionId);
        await (client ?? Client).SendAsync(notifyRequest);

        return sessionId;
    }

    /// <summary>
    /// Extracts JSON-RPC result from SSE or plain JSON response body.
    /// SSE format: "event: message\ndata: {json}\n\n"
    /// </summary>
    private static string ExtractJsonFromBody(string body)
    {
        // If it looks like SSE, extract the data line(s)
        if (body.Contains("event:") || body.Contains("data:"))
        {
            var lines = body.Split('\n');
            foreach (var line in lines)
            {
                if (line.StartsWith("data:", StringComparison.Ordinal))
                {
                    var data = line["data:".Length..].Trim();
                    if (data.StartsWith('{') || data.StartsWith('['))
                        return data;
                }
            }
        }
        return body;
    }

    [Fact]
    public async Task ToolsList_ContainsRollD6_AndRollXdY()
    {
        var sessionId = await InitializeSession();

        var (response, body) = await SendMcpRequest(
            """{"jsonrpc":"2.0","method":"tools/list","id":1}""",
            sessionId: sessionId);

        Assert.True(response.IsSuccessStatusCode,
            $"Expected success status code but got {response.StatusCode}. Body: {body}");

        var json = ExtractJsonFromBody(body);
        // MCP SDK converts method names to snake_case: RollD6 -> roll_d6, RollXdY -> roll_xd_y
        Assert.Contains("roll_d6", json, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("roll_xd_y", json, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task ProtectedResourceMetadata_ContainsDiceRollScope()
    {
        var response = await Client.GetAsync("/.well-known/oauth-protected-resource");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);

        var json = await response.Content.ReadFromJsonAsync<JsonDocument>();
        Assert.NotNull(json);

        Assert.True(json!.RootElement.TryGetProperty("scopes_supported", out var scopes));
        Assert.Equal(JsonValueKind.Array, scopes.ValueKind);

        var scopeValues = scopes.EnumerateArray()
            .Select(s => s.GetString())
            .ToList();
        Assert.Contains("dice:roll", scopeValues);
    }

    [Fact]
    public async Task RollD6_WithoutAuth_ReturnsResult()
    {
        var sessionId = await InitializeSession();

        var (response, body) = await SendMcpRequest(
            """{"jsonrpc":"2.0","method":"tools/call","id":2,"params":{"name":"roll_d6","arguments":{}}}""",
            sessionId: sessionId);

        Assert.True(response.IsSuccessStatusCode,
            $"Expected success but got {response.StatusCode}. Body: {body}");

        var json = ExtractJsonFromBody(body);
        Assert.DoesNotContain("\"isError\":true", json);
    }

    [Fact]
    public async Task RollXdY_WithoutAuth_ReturnsAuthError()
    {
        var sessionId = await InitializeSession();

        var (response, body) = await SendMcpRequest(
            """{"jsonrpc":"2.0","method":"tools/call","id":3,"params":{"name":"roll_xd_y","arguments":{"x":2,"y":6}}}""",
            sessionId: sessionId);

        var json = ExtractJsonFromBody(body);
        Assert.Contains("Authentication required", json);
        Assert.Contains("isError", json);
    }
}
