using System.Reflection;
using System.Text.Json;
using McpAuth.Authorization;

namespace McpAuth.Tests;

[Trait("Category", "Phase4")]
public class DiceToolsTests
{
    [Fact]
    public void RollD6_Returns_ValueBetween1And6()
    {
        for (int i = 0; i < 100; i++)
        {
            var result = DiceTools.RollD6();
            Assert.InRange(result, 1, 6);
        }
    }

    [Fact]
    public void RollXdY_3d6_ReturnsJsonWithRollsArrayAndTotal()
    {
        var json = DiceTools.RollXdY(3, 6);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var rolls = root.GetProperty("rolls");
        Assert.Equal(JsonValueKind.Array, rolls.ValueKind);
        Assert.Equal(3, rolls.GetArrayLength());

        var total = root.GetProperty("total").GetInt32();
        var sum = 0;
        foreach (var roll in rolls.EnumerateArray())
        {
            var val = roll.GetInt32();
            Assert.InRange(val, 1, 6);
            sum += val;
        }
        Assert.Equal(sum, total);
    }

    [Fact]
    public void RollXdY_1d6_ReturnsJsonWithSingleRollAndMatchingTotal()
    {
        var json = DiceTools.RollXdY(1, 6);
        using var doc = JsonDocument.Parse(json);
        var root = doc.RootElement;

        var rolls = root.GetProperty("rolls");
        Assert.Equal(1, rolls.GetArrayLength());

        var singleRoll = rolls[0].GetInt32();
        var total = root.GetProperty("total").GetInt32();
        Assert.Equal(singleRoll, total);
    }

    [Theory]
    [InlineData(0, 6)]
    [InlineData(-1, 6)]
    public void RollXdY_XBelowMinimum_ThrowsArgumentOutOfRangeException(int x, int y)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => DiceTools.RollXdY(x, y));
        Assert.Equal("x", ex.ParamName);
    }

    [Fact]
    public void RollXdY_XAboveMaximum_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => DiceTools.RollXdY(101, 6));
        Assert.Equal("x", ex.ParamName);
    }

    [Theory]
    [InlineData(1, 1)]
    [InlineData(1, 0)]
    public void RollXdY_YBelowMinimum_ThrowsArgumentOutOfRangeException(int x, int y)
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => DiceTools.RollXdY(x, y));
        Assert.Equal("y", ex.ParamName);
    }

    [Fact]
    public void RollXdY_YAboveMaximum_ThrowsArgumentOutOfRangeException()
    {
        var ex = Assert.Throws<ArgumentOutOfRangeException>(() => DiceTools.RollXdY(1, 1001));
        Assert.Equal("y", ex.ParamName);
    }

    [Fact]
    public void RollXdY_HasMcpAuthorizeAttribute_WithDiceRollScope()
    {
        var method = typeof(DiceTools).GetMethod(nameof(DiceTools.RollXdY))!;
        var attr = method.GetCustomAttribute<McpAuthorizeAttribute>();

        Assert.NotNull(attr);
        Assert.Single(attr.Scopes);
        Assert.Equal("dice:roll", attr.Scopes[0]);
    }

    [Fact]
    public void RollD6_DoesNotHaveMcpAuthorizeAttribute()
    {
        var method = typeof(DiceTools).GetMethod(nameof(DiceTools.RollD6))!;
        var attr = method.GetCustomAttribute<McpAuthorizeAttribute>();

        Assert.Null(attr);
    }
}
