using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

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
