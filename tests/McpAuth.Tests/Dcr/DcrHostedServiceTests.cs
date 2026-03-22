#if NET9_0_OR_GREATER
using McpAuth.Dcr;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using System.Net;
using System.Text.Json;

namespace McpAuth.Tests.Dcr;

[Trait("Category", "Phase3")]
public class DcrHostedServiceTests : IDisposable
{
    private readonly string _tempDir;

    public DcrHostedServiceTests()
    {
        _tempDir = Path.Combine(Path.GetTempPath(), "dcr-hosted-test-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(_tempDir);
    }

    public void Dispose()
    {
        if (Directory.Exists(_tempDir))
            Directory.Delete(_tempDir, recursive: true);
    }

    [Fact]
    public async Task StartAsync_WithAudienceConfigured_SkipsDcrEntirely()
    {
        var options = new McpAuthOptions
        {
            AuthServerUrl = "https://auth.example.com/realms/test",
            Audience = "pre-configured-audience"
        };

        var callTracker = new CallTrackingHandler();
        var dcrClient = new DcrClient(new HttpClient(callTracker));
        var persistence = new DcrPersistence(_tempDir);
        var discoveryClient = new HttpClient(callTracker);
        var logger = NullLogger<DcrHostedService>.Instance;

        var service = new DcrHostedService(options, dcrClient, persistence, discoveryClient, logger);

        await service.StartAsync(CancellationToken.None);

        Assert.Equal("pre-configured-audience", options.Audience);
        Assert.Equal(0, callTracker.CallCount);
    }

    [Fact]
    public async Task StartAsync_WithPersistedClientId_UsesPersistedValue_SkipsDcr()
    {
        // Pre-persist a client file
        var persistence = new DcrPersistence(_tempDir);
        await persistence.SaveAsync(new DcrResponse
        {
            ClientId = "persisted-client-123",
            ClientName = "Test",
            AuthServerUrl = "https://auth.example.com/realms/test"
        });

        var options = new McpAuthOptions
        {
            AuthServerUrl = "https://auth.example.com/realms/test",
            Audience = null!
        };

        var callTracker = new CallTrackingHandler();
        var dcrClient = new DcrClient(new HttpClient(callTracker));
        var discoveryClient = new HttpClient(callTracker);
        var logger = NullLogger<DcrHostedService>.Instance;

        var service = new DcrHostedService(options, dcrClient, persistence, discoveryClient, logger);

        await service.StartAsync(CancellationToken.None);

        Assert.Equal("persisted-client-123", options.Audience);
        Assert.Equal(0, callTracker.CallCount);
    }

    [Fact]
    public async Task StartAsync_WithNoAudienceNoPersistedFile_PerformsDcrAndSetsAudience()
    {
        var options = new McpAuthOptions
        {
            AuthServerUrl = "https://auth.example.com/realms/test",
            Audience = null!,
            ServerUrl = "http://localhost:5000"
        };

        // Discovery handler returns registration_endpoint
        var discoveryHandler = new MockDiscoveryHandler(
            "https://auth.example.com/realms/test/clients-registrations/openid-connect");

        // DCR handler returns 201 with client_id
        var dcrHandler = new MockDcrHandler("new-dcr-client-id");

        var dcrClient = new DcrClient(new HttpClient(dcrHandler));
        var persistence = new DcrPersistence(_tempDir);
        var discoveryClient = new HttpClient(discoveryHandler);
        var logger = NullLogger<DcrHostedService>.Instance;

        var service = new DcrHostedService(options, dcrClient, persistence, discoveryClient, logger);

        await service.StartAsync(CancellationToken.None);

        Assert.Equal("new-dcr-client-id", options.Audience);

        // Verify persistence
        var loaded = await persistence.LoadAsync();
        Assert.NotNull(loaded);
        Assert.Equal("new-dcr-client-id", loaded!.ClientId);
    }

    [Fact]
    public async Task StartAsync_WhenDcrFails_ThrowsToBlockStartup()
    {
        var options = new McpAuthOptions
        {
            AuthServerUrl = "https://auth.example.com/realms/test",
            Audience = null!,
            ServerUrl = "http://localhost:5000"
        };

        var discoveryHandler = new MockDiscoveryHandler(
            "https://auth.example.com/realms/test/clients-registrations/openid-connect");

        // DCR handler returns 400 (failure)
        var dcrHandler = new MockHttpHandler(HttpStatusCode.BadRequest, "{\"error\":\"invalid_request\"}");

        var dcrClient = new DcrClient(new HttpClient(dcrHandler));
        var persistence = new DcrPersistence(_tempDir);
        var discoveryClient = new HttpClient(discoveryHandler);
        var logger = NullLogger<DcrHostedService>.Instance;

        var service = new DcrHostedService(options, dcrClient, persistence, discoveryClient, logger);

        await Assert.ThrowsAsync<InvalidOperationException>(
            () => service.StartAsync(CancellationToken.None));
    }

    [Fact]
    public async Task StartAsync_DiscoversRegistrationEndpointFromOidcDiscovery()
    {
        var options = new McpAuthOptions
        {
            AuthServerUrl = "https://auth.example.com/realms/mcp-dice",
            Audience = null!,
            ServerUrl = "http://localhost:5000"
        };

        var expectedRegistrationEndpoint =
            "https://auth.example.com/realms/mcp-dice/clients-registrations/openid-connect";
        var discoveryHandler = new MockDiscoveryHandler(expectedRegistrationEndpoint);
        var capturingDcrHandler = new CapturingDcrHandler();

        var dcrClient = new DcrClient(new HttpClient(capturingDcrHandler));
        var persistence = new DcrPersistence(_tempDir);
        var discoveryClient = new HttpClient(discoveryHandler);
        var logger = NullLogger<DcrHostedService>.Instance;

        var service = new DcrHostedService(options, dcrClient, persistence, discoveryClient, logger);

        await service.StartAsync(CancellationToken.None);

        // DcrClient was called, meaning discovery endpoint was used
        Assert.NotNull(capturingDcrHandler.CapturedUri);
        Assert.Equal(expectedRegistrationEndpoint, capturingDcrHandler.CapturedUri!.ToString());
    }

    [Fact]
    public async Task StopAsync_CompletesImmediately()
    {
        var options = new McpAuthOptions
        {
            AuthServerUrl = "https://auth.example.com/realms/test",
            Audience = "test"
        };

        var service = new DcrHostedService(
            options,
            new DcrClient(new HttpClient()),
            new DcrPersistence(_tempDir),
            new HttpClient(),
            NullLogger<DcrHostedService>.Instance);

        var task = service.StopAsync(CancellationToken.None);
        Assert.True(task.IsCompleted);
    }

    #region Test Helpers

    private class CallTrackingHandler : HttpMessageHandler
    {
        public int CallCount { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CallCount++;
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));
        }
    }

    private class MockHttpHandler : HttpMessageHandler
    {
        private readonly HttpStatusCode _statusCode;
        private readonly string _body;

        public MockHttpHandler(HttpStatusCode statusCode, string body)
        {
            _statusCode = statusCode;
            _body = body;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            return Task.FromResult(new HttpResponseMessage(_statusCode)
            {
                Content = new StringContent(_body, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }

    private class MockDiscoveryHandler : HttpMessageHandler
    {
        private readonly string _registrationEndpoint;

        public MockDiscoveryHandler(string registrationEndpoint)
        {
            _registrationEndpoint = registrationEndpoint;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var discoveryDoc = JsonSerializer.Serialize(new
            {
                issuer = "https://auth.example.com/realms/test",
                registration_endpoint = _registrationEndpoint,
                token_endpoint = "https://auth.example.com/realms/test/protocol/openid-connect/token",
                authorization_endpoint = "https://auth.example.com/realms/test/protocol/openid-connect/auth"
            });

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(discoveryDoc, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }

    private class MockDcrHandler : HttpMessageHandler
    {
        private readonly string _clientId;

        public MockDcrHandler(string clientId)
        {
            _clientId = clientId;
        }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            var responseJson = JsonSerializer.Serialize(new
            {
                client_id = _clientId,
                client_name = "MCP Server - Test",
                registration_access_token = "test-rat"
            });

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent(responseJson, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }

    private class CapturingDcrHandler : HttpMessageHandler
    {
        public Uri? CapturedUri { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            CapturedUri = request.RequestUri;

            var responseJson = JsonSerializer.Serialize(new
            {
                client_id = "captured-client",
                client_name = "Captured"
            });

            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.Created)
            {
                Content = new StringContent(responseJson, System.Text.Encoding.UTF8, "application/json")
            });
        }
    }

    #endregion
}
#endif
