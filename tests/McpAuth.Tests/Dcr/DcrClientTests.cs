#if NET9_0_OR_GREATER
using McpAuth.Dcr;
using System.Net;
using System.Text.Json;

namespace McpAuth.Tests.Dcr;

[Trait("Category", "Phase3")]
public class DcrClientTests
{
    private static HttpClient CreateMockHttpClient(HttpStatusCode statusCode, string responseBody)
    {
        var handler = new MockHttpMessageHandler(statusCode, responseBody);
        return new HttpClient(handler);
    }

    [Fact]
    public async Task RegisterAsync_With201Response_ReturnsDcrResponseWithClientId()
    {
        var responseJson = JsonSerializer.Serialize(new
        {
            client_id = "registered-client-id",
            client_name = "MCP Server - TestApp",
            registration_access_token = "eyJhbGci.test.token",
            redirect_uris = new[] { "http://localhost:3000/callback" }
        });

        var httpClient = CreateMockHttpClient(HttpStatusCode.Created, responseJson);
        var dcrClient = new DcrClient(httpClient);

        var result = await dcrClient.RegisterAsync(
            "https://auth.example.com/realms/mcp-dice/clients-registrations/openid-connect",
            "MCP Server - TestApp",
            "http://localhost:3000");

        Assert.Equal("registered-client-id", result.ClientId);
        Assert.Equal("MCP Server - TestApp", result.ClientName);
        Assert.Equal("eyJhbGci.test.token", result.RegistrationAccessToken);
    }

    [Fact]
    public async Task RegisterAsync_WithNon201Response_ThrowsInvalidOperationException()
    {
        var httpClient = CreateMockHttpClient(HttpStatusCode.BadRequest, "{\"error\":\"invalid_request\"}");
        var dcrClient = new DcrClient(httpClient);

        var ex = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            dcrClient.RegisterAsync(
                "https://auth.example.com/realms/mcp-dice/clients-registrations/openid-connect",
                "TestApp",
                "http://localhost:3000"));

        Assert.Contains("400", ex.Message);
    }

    [Fact]
    public async Task RegisterAsync_SendsCorrectJsonBody()
    {
        var capturingHandler = new CapturingHttpMessageHandler();
        var httpClient = new HttpClient(capturingHandler);
        var dcrClient = new DcrClient(httpClient);

        var result = await dcrClient.RegisterAsync(
            "https://auth.example.com/register",
            "MCP Server - DiceServer",
            "http://localhost:5000");

        Assert.NotNull(capturingHandler.CapturedContent);
        var body = capturingHandler.CapturedContent!;

        var doc = JsonDocument.Parse(body);
        var root = doc.RootElement;

        Assert.Equal("MCP Server - DiceServer", root.GetProperty("client_name").GetString());
        Assert.Contains("http://localhost:5000/callback", root.GetProperty("redirect_uris").EnumerateArray().Select(e => e.GetString()));
        Assert.Contains("authorization_code", root.GetProperty("grant_types").EnumerateArray().Select(e => e.GetString()));
        Assert.Contains("code", root.GetProperty("response_types").EnumerateArray().Select(e => e.GetString()));
        Assert.Equal("none", root.GetProperty("token_endpoint_auth_method").GetString());
    }

    [Fact]
    public async Task RegisterAsync_PostsToCorrectEndpoint()
    {
        var capturingHandler = new CapturingHttpMessageHandler();
        var httpClient = new HttpClient(capturingHandler);
        var dcrClient = new DcrClient(httpClient);

        var endpoint = "https://auth.example.com/realms/mcp-dice/clients-registrations/openid-connect";
        await dcrClient.RegisterAsync(endpoint, "Test", "http://localhost:3000");

        Assert.Equal(endpoint, capturingHandler.CapturedUri?.ToString());
        Assert.Equal(HttpMethod.Post, capturingHandler.CapturedMethod);
    }

    /// <summary>
    /// Mock handler that returns a fixed response.
    /// </summary>
    private class MockHttpMessageHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        private readonly string _responseBody;

        public MockHttpMessageHandler(HttpStatusCode statusCode, string responseBody)
        {
            _statusCode = statusCode;
            _responseBody = responseBody;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_responseBody, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }

    /// <summary>
    /// Handler that captures the request and returns a 201 with a valid DCR response.
    /// </summary>
    private class CapturingHttpMessageHandler : HttpMessageHandler
    {
        public string? CapturedContent { get; private set; }
        public Uri? CapturedUri { get; private set; }
        public HttpMethod? CapturedMethod { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CapturedUri = request.RequestUri;
            CapturedMethod = request.Method;
            if (request.Content is not null)
                CapturedContent = await request.Content.ReadAsStringAsync(cancellationToken);

            var responseJson = JsonSerializer.Serialize(new
            {
                client_id = "captured-client-id",
                client_name = "Captured"
            });

            return new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent(responseJson, System.Text.Encoding.UTF8, "application/json")
            };
        }
    }
}
#endif
