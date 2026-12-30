using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class DeadBlastStandTests
{
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, true)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    public void StaysOutUntilItHasBlownUp(bool ran, bool inCombat, bool stands)
        => Assert.Equal(stands, DeadBlastRule.Stands(ran, inCombat));

    [Theory]
    [InlineData(42771u, 20.5f, 11f)]   // the Huldu's weakens with distance
    [InlineData(44350u, 18.5f, 18.5f)] // the Dreamer's killed at 11.6 yalms
    [InlineData(1u, 12f, 0f)]          // not known to kill
    public void WhereItKills(uint cast, float radius, float within)
        => Assert.Equal(within, DeadBlastRule.KillsWithin(cast, radius));
}
