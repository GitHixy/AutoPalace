using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class ShieldRuleTests
{
    private const uint Reaper = 39, Pictomancer = 42, Warrior = 21;

    [Theory]
    [InlineData(Reaper, 1f, 1, 1f, true)]
    [InlineData(Reaper, 1f, 0, 1f, false)] // still running at us
    [InlineData(Reaper, 1f, 1, 0.1f, false)] // dead before it hits again
    [InlineData(Pictomancer, 0.95f, 1, 1f, false)] // two minutes of recast: not at the first scratch
    [InlineData(Pictomancer, 0.85f, 1, 1f, true)]
    public void Pressed_when_a_hit_is_near(uint job, float hp, int inReach, float enemyHp, bool pressed)
        => Assert.Equal(pressed, ShieldRule.For(job)!.Value.Worth(hp, inReach, enemyHp));

    [Fact]
    public void Other_jobs_have_none() => Assert.Null(ShieldRule.For(Warrior));
}
