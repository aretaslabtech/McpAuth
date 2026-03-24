using McpAuth.Authorization;
using McpAuth.DependencyInjection;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.WithOrigins("https://chatgpt.com", "https://chat.openai.com")
              .AllowAnyHeader()
              .AllowAnyMethod()
              .AllowCredentials();
    });
});

builder.Services.AddMcpOAuth2(options =>
{
    options.AuthServerUrl = builder.Configuration.GetValue<string>("McpAuth:AuthServerUrl")
        ?? "https://auth.aretaslab.tech/realms/mcp-dice";
    options.Audience = builder.Configuration.GetValue<string>("McpAuth:Audience")
        ?? "dice-server";
    options.ServerUrl = builder.Configuration.GetValue<string>("McpAuth:ServerUrl")
        ?? "https://mcp-dice.aretaslab.tech";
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

app.UseCors();
app.UseMcpOAuth2();  // Wire auth middleware with PRM injection (RFC 7591 compliance)
app.MapMcp();

app.Run("http://localhost:3000");

public partial class Program { }
