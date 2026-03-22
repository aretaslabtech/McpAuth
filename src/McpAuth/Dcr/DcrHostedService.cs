#if NET9_0_OR_GREATER
using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace McpAuth.Dcr;

/// <summary>
/// IHostedService that orchestrates Dynamic Client Registration (RFC 7591) at startup.
/// Runs before Kestrel starts accepting connections, ensuring McpAuthOptions.Audience
/// is set before any JWT validation occurs.
/// </summary>
internal class DcrHostedService : IHostedService
{
    private readonly McpAuthOptions _options;
    private readonly DcrClient _dcrClient;
    private readonly DcrPersistence _persistence;
    private readonly HttpClient _discoveryClient;
    private readonly ILogger<DcrHostedService> _logger;

    public DcrHostedService(
        McpAuthOptions options,
        DcrClient dcrClient,
        DcrPersistence persistence,
        HttpClient discoveryClient,
        ILogger<DcrHostedService> logger)
    {
        _options = options;
        _dcrClient = dcrClient;
        _persistence = persistence;
        _discoveryClient = discoveryClient;
        _logger = logger;
    }

    /// <summary>
    /// Executes DCR lifecycle at startup:
    /// 1. If Audience is configured, skip entirely (D-12)
    /// 2. If persisted client_id exists, use it (D-11)
    /// 3. Otherwise, perform DCR and persist result (D-10)
    /// </summary>
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        // D-12: If Audience is already configured, skip DCR entirely
        if (!string.IsNullOrWhiteSpace(_options.Audience))
        {
            _logger.LogDebug("McpAuthOptions.Audience is configured ('{Audience}'). Skipping DCR.", _options.Audience);
            return;
        }

        // D-09: Check for persisted client_id
        var persisted = await _persistence.LoadAsync();
        if (persisted is not null && !string.IsNullOrWhiteSpace(persisted.ClientId))
        {
            // D-11: Use persisted value
            _options.Audience = persisted.ClientId;
            _logger.LogInformation("Loaded persisted client_id '{ClientId}' from {File}.", persisted.ClientId, DcrPersistence.FileName);
            return;
        }

        // Discover registration_endpoint from OIDC discovery
        var discoveryUrl = _options.AuthServerUrl.TrimEnd('/') + "/.well-known/openid-configuration";
        var discoveryResponse = await _discoveryClient.GetAsync(discoveryUrl, cancellationToken);
        discoveryResponse.EnsureSuccessStatusCode();
        var discoveryDoc = await discoveryResponse.Content.ReadFromJsonAsync<JsonDocument>(cancellationToken: cancellationToken);
        var registrationEndpoint = discoveryDoc!.RootElement.GetProperty("registration_endpoint").GetString()
            ?? throw new InvalidOperationException("OIDC discovery document does not contain registration_endpoint");

        // D-10: Perform DCR. If it fails, throw to block startup.
        var clientName = $"MCP Server - {System.Reflection.Assembly.GetEntryAssembly()?.GetName().Name ?? "Unknown"}";
        var serverUrl = _options.ServerUrl ?? "http://localhost:3000";

        _logger.LogInformation("No Audience configured and no persisted client. Performing DCR against {Endpoint}...", registrationEndpoint);
        var response = await _dcrClient.RegisterAsync(registrationEndpoint, clientName, serverUrl);

        // Persist the result
        response.AuthServerUrl = _options.AuthServerUrl;
        await _persistence.SaveAsync(response);

        // Set Audience for JWT validation
        _options.Audience = response.ClientId;
        _logger.LogInformation("DCR successful. Registered client_id '{ClientId}'. Persisted to {File}.", response.ClientId, DcrPersistence.FileName);
    }

    /// <summary>
    /// No cleanup needed.
    /// </summary>
    public Task StopAsync(CancellationToken cancellationToken) => Task.CompletedTask;
}
#endif
