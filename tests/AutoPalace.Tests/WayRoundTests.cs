using System.Numerics;
using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class WayRoundTests
{
    /// <summary>Stopped by a wall with the blast's edge behind it: the ways out are along the wall, within what's left of the cast.</summary>
    [Fact]
    public void Along_the_wall_that_stopped_the_walk_out()
    {
        Vector3 caster = new(301.6f, 0, -286.4f), at = new(309.9f, 0, -284f);
        const float Wall = 310.6f, Radius = 11f, Reach = 1.8f * 6f;
        var search = new StepSearch(at, Reach, (_, to) => to.X < Wall - 0.4f ? (to, 1f) : null,
            spot => Vector3.Distance(caster, spot) >= Radius);

        Assert.True(search.Run(() => false));
        Assert.NotNull(search.Path);
        Assert.All(search.Path, p => Assert.True(p.X < Wall));
        Assert.True(Vector3.Distance(caster, search.Path[^1]) >= Radius);
    }
}
