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
});

builder.Services.AddMcpServer()
    .WithHttpTransport();

var app = builder.Build();

app.MapMcpOAuth2Metadata();
app.MapMcp().RequireAuthorization();

app.Run("http://localhost:3000");

public partial class Program { }
