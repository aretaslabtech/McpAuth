#if NET9_0_OR_GREATER
using Microsoft.Extensions.DependencyInjection;

namespace McpAuth;

/// <summary>
/// Fluent builder interface returned by AddMcpOAuth2() for future extension chaining.
/// Phase 3 will add methods like .WithToolAuthorization() and .WithDynamicClientRegistration().
/// </summary>
public interface IMcpOAuth2Builder
{
    /// <summary>
    /// Gets the service collection being configured.
    /// </summary>
    IServiceCollection Services { get; }
}
#endif
