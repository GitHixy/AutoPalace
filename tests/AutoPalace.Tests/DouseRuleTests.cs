using System.Linq;
using System.Numerics;
using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class DouseRuleTests
{
    private const float Hitbox = 5.75f;

    private static float Past(Vector2 p, Vector2 a, Vector2 b)
    {
        var ab = b - a;
        var t = ab.LengthSquared() < 0.0001f ? 0 : System.Math.Clamp(Vector2.Dot(p - a, ab) / ab.LengthSquared(), 0, 1);
        return Vector2.Distance(p, a + ab * t);
    }

    [Theory]
    [InlineData(0, 0, 6, 0)]
    [InlineData(3, -4, 5, 2)]
    [InlineData(3, 10, 3, 16)]
    [InlineData(-8, -6, -12, -11)]
    [InlineData(1, 14, 0, 7)]
    [InlineData(5, 5, 5, 5)]
    public void FarEnoughForTheWholeBossToFollowOut(float x, float z, float meX, float meZ)
    {
        Vector2 puddle = new(x, z), me = new(meX, meZ);
        var way = DouseRule.Way(me, puddle, Hitbox, Vector2.Zero, _ => true);
        Assert.NotEmpty(way);
        Assert.All(way, p => Assert.True(p.Length() <= 23.6f));
        // The boss stops about 3 y past its hitbox from us.
        Assert.True(Vector2.Distance(way[^1], puddle) - Hitbox - 3f >= DouseRule.Out(Hitbox) - 0.6f, $"{Vector2.Distance(way[^1], puddle)}");
        var at = me;
        foreach (var p in way)
        {
            Assert.True(Past(puddle, at, p) >= System.MathF.Min(DouseRule.Puddle + 0.9f, Vector2.Distance(at, puddle) - 0.1f));
            at = p;
        }
        Assert.True(way.Zip(way.Skip(1)).Sum(s => Vector2.Distance(s.First, s.Second)) + Vector2.Distance(me, way[0]) < 48f);
    }

    [Fact]
    public void StraightOutWhenNothingIsInTheWay()
        => Assert.Single(DouseRule.Way(new(-6, 0), new(3, 0), Hitbox, Vector2.Zero, _ => true));

    [Fact]
    public void NowhereToGo()
        => Assert.Empty(DouseRule.Way(new(6, 0), Vector2.Zero, Hitbox, Vector2.Zero, _ => false));
}
