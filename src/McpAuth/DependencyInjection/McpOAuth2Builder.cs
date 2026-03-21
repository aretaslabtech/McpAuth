#if NET9_0_OR_GREATER
using Microsoft.Extensions.DependencyInjection;

namespace McpAuth.DependencyInjection;

/// <summary>
/// Internal implementation of IMcpOAuth2Builder that wraps the service collection.
/// </summary>
internal class McpOAuth2Builder : IMcpOAuth2Builder
{
    public IServiceCollection Services { get; }

    public McpOAuth2Builder(IServiceCollection services)
    {
        Services = services ?? throw new ArgumentNullException(nameof(services));
    }
}
#endif
