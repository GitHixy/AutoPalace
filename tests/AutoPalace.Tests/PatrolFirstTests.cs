using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class ClearedGoldTests
{
    [Theory]
    [InlineData(false, false, false, 40, false, true)]
    [InlineData(true, false, false, 25, true, true)]
    [InlineData(true, false, false, 40, true, false)]   // tanks fight where they stand
    [InlineData(false, true, false, 10, true, false)]   // the way out open: the other rules
    [InlineData(false, false, true, 10, true, false)]
    [InlineData(false, false, false, 60, false, false)]
    [InlineData(false, false, false, 60, true, true)]   // the fight ran off from its room
    [InlineData(false, false, false, 90, true, false)]
    public void BeforeTheNextMonster(bool tank, bool open, bool hurry, float distance, bool met, bool first)
        => Assert.Equal(first, CofferDetour.Cleared(tank, open, hurry, distance, met));
}

public class TooLateForCoffersTests
{
    [Theory]
    [InlineData(false, -1, 2, false)]
    [InlineData(true, -1, 20, true)]     // the set itself is late
    [InlineData(false, 1, 10, false)]
    [InlineData(false, 1, 2, true)]
    [InlineData(false, 2.9, 20, false)]
    [InlineData(false, 3.1, 20, true)]
    [InlineData(false, 0.1, -1, true)]
    public void DependsOnHowLongAndOnTheSet(bool setLate, double over, double spare, bool late)
        => Assert.Equal(late, CofferDetour.TooLate(setLate, System.TimeSpan.FromMinutes(over), System.TimeSpan.FromMinutes(spare)));
}

public class ShotGoneTests
{
    [Theory]
    [InlineData(null, 10, false)]
    [InlineData(0.1f, 10, true)]    // out at one, and the patrol walks in
    [InlineData(1.5f, 1.4, false)]  // the last one of the fight before
    [InlineData(1.5f, 5, true)]
    public void OnlyOneFiredSinceTheLastFight(float? gcd, double outOfCombat, bool gone)
        => Assert.Equal(gone, LureRule.ShotGone(gcd, outOfCombat));
}

public class PullFromCloserTests
{
    [Theory]
    [InlineData(22f, 17f)]
    [InlineData(17f, 12f)]     // not from the same spot again
    [InlineData(9f, 5f)]
    [InlineData(7f, null)]
    public void EachTryComesFromCloser(float reach, float? next)
        => Assert.Equal(next, LureRule.Closer(reach));
}

public class PatrolFirstTests
{
    [Theory]
    [InlineData(false, 20f, 28f, 15f, true)]
    [InlineData(true, 20f, 15f, 15f, false)]  // a tank: no difference
    [InlineData(false, 20f, 31f, 15f, false)] // too far out of the way
    [InlineData(false, 20f, 22f, 26f, false)] // not the same company
    public void ThePatrolComesBeforeTheSleepers(bool tank, float toPicked, float toPatrol, float apart, bool first)
        => Assert.Equal(first, LureRule.PatrolFirst(tank, toPicked, toPatrol, apart));
}
