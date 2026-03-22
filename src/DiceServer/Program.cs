using McpAuth.Authorization;
using McpAuth.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddMcpOAuth2(options =>
{
    options.AuthServerUrl = builder.Configuration.GetValue<string>("McpAuth:AuthServerUrl")
        ?? "https://auth.aretaslab.tech/realms/mcp-dice";
    options.Audience = builder.Configuration.GetValue<string>("McpAuth:Audience")
        ?? "dice-server";
    options.ServerUrl = builder.Configuration.GetValue<string>("McpAuth:ServerUrl")
        ?? "http://localhost:3000";
    options.ScopesSupported = ["dice:roll"];
});

builder.Services.AddMcpServer()
    .WithHttpTransport()
    .WithTools<DiceTools>()
    .AddAuthorizationFilters()
    .WithRequestFilters(filters =>
    {
        filters.AddCallToolFilter(McpAuthorizationFilter.Create());
    });

var app = builder.Build();

app.MapMcpOAuth2Metadata();
app.MapMcp();

app.Run("http://localhost:3000");

public partial class Program { }
