using System.ComponentModel;
using System.Text.Json;
using McpAuth.Authorization;
using ModelContextProtocol.Server;

[McpServerToolType]
public sealed class DiceTools
{
    [McpServerTool, Description("Roll a single six-sided die. Returns a number 1-6. No authentication required.")]
    public static int RollD6()
    {
        return Random.Shared.Next(1, 7);
    }

    [McpServerTool, Description("Roll x dice with y faces each. Returns individual rolls and total. Requires dice:roll scope.")]
    [McpAuthorize(Scopes = ["dice:roll"])]
    public static string RollXdY(
        [Description("Number of dice to roll (1-100)")] int x,
        [Description("Number of faces per die (2-1000)")] int y)
    {
        if (x < 1 || x > 100)
            throw new ArgumentOutOfRangeException(nameof(x), "x must be between 1 and 100");
        if (y < 2 || y > 1000)
            throw new ArgumentOutOfRangeException(nameof(y), "y must be between 2 and 1000");

        var rolls = Enumerable.Range(0, x)
            .Select(_ => Random.Shared.Next(1, y + 1))
            .ToArray();

        return JsonSerializer.Serialize(new { rolls, total = rolls.Sum() });
    }
}
