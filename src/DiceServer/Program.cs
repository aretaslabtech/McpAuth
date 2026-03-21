var builder = WebApplication.CreateBuilder(args);
var app = builder.Build();

app.MapGet("/", () => "DiceServer MCP Demo - Phase 1 placeholder");

app.Run();

public partial class Program { }
