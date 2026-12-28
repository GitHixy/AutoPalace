using System.Numerics;
using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

public class PatrolWatchTests
{
    private const float Reach = 10.5f;
    private static readonly DateTime T = new(2026, 1, 1);

    /// <summary>One monster looked at four times a second, from second 0 to <paramref name="until"/>.</summary>
    private static PatrolWatch Watch(Func<float, Vector3> where, float until, Func<Vector3, Vector3, bool>? open = null)
    {
        var watch = new PatrolWatch();
        for (var s = 0f; s <= until; s += 0.25f) watch.Look(T.AddSeconds(s), [new(1, where(s), 1f)], open);
        return watch;
    }

    [Fact]
    public void OneThatWalksOurWayIsArriving()
    {
        var w = Assert.Single(Watch(s => new(30 - 2 * s, 0, 0), 4).Walkers);
        // At 22 y, 10.5 to go at 2 y/s.
        Assert.InRange(w.Reaches(Vector3.Zero, Reach)!.Value, 5f, 6f);
        Assert.False(w.KnownRound);
    }

    [Fact]
    public void OneThatWalksAwayOrPastIsNot()
    {
        Assert.Null(Assert.Single(Watch(s => new(20 + 2 * s, 0, 0), 4).Walkers).Reaches(Vector3.Zero, Reach));
        Assert.Null(Assert.Single(Watch(s => new(20 - 2 * s, 0, 15), 4).Walkers).Reaches(Vector3.Zero, Reach));
    }

    [Fact]
    public void StandingOrRunningIsNoPatrol()
    {
        Assert.Empty(Watch(_ => new(15, 0, 0), 4).Walkers);
        Assert.Empty(Watch(s => new(40 - 6 * s, 0, 0), 4).Walkers);
    }

    [Fact]
    public void TwoSecondsInSightAreNeeded() => Assert.Empty(Watch(s => new(30 - 2 * s, 0, 0), 1.5f).Walkers);

    /// <summary>Back and forth between 0 and 20 on X, at 2 y/s.</summary>
    private static Vector3 BackAndForth(float s) => new(s % 20 is var t && t <= 10 ? 2 * t : 40 - 2 * t, 0, 0);

    [Fact]
    public void AKnownRoundIsFollowedRoundItsCorner()
    {
        // At 26 s it's at 12 going up; it turns at 20 and is back at 12 eight seconds later.
        var w = Assert.Single(Watch(BackAndForth, 26).Walkers);
        Assert.True(w.KnownRound);
        Assert.InRange(w.Way[16].X, 9f, 15f);
        Assert.All(w.Way, p => Assert.InRange(p.X, 0f, 20f));
    }

    [Fact]
    public void ComingBackTheOtherWayIsNotTheSameRound()
        => Assert.False(Assert.Single(Watch(BackAndForth, 16).Walkers).KnownRound);

    [Fact]
    public void StraightOnEndsAtAWall()
    {
        var w = Assert.Single(Watch(s => new(30 - 2 * s, 0, 0), 4, (_, to) => to.X > 15).Walkers);
        Assert.Null(w.Reaches(Vector3.Zero, Reach));
    }

    [Fact]
    public void AFightWipesItsRound()
    {
        var watch = Watch(BackAndForth, 26);
        watch.Forget(1);
        watch.Look(T.AddSeconds(27), [new(1, BackAndForth(27), 1f)]);
        Assert.Empty(watch.Walkers);
    }

    [Fact]
    public void ASpotAsideIsClearAndOneOnItsWayIsNot()
    {
        var w = Assert.Single(Watch(s => new(30 - 2 * s, 0, 0), 4).Walkers);
        Assert.False(w.Passes(new(0, 0, 18), Reach, 2));
        Assert.True(w.Passes(new(-8, 0, 0), Reach, 2));
    }

    [Fact]
    public void WalkingTowardsItMeetsItAndWalkingAsideDoesNot()
    {
        var w = Assert.Single(Watch(s => new(30 - 2 * s, 0, 0), 4).Walkers);
        Assert.True(w.Meets(Vector3.Zero, [new(12, 0, 0)], Reach, 6));
        Assert.False(w.Meets(Vector3.Zero, [new(0, 0, 18)], Reach, 6));
    }
}
