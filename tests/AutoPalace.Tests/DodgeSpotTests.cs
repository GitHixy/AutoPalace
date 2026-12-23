using System.Numerics;
using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

/// <summary>Dodge spots around a caster at the origin; we stand 3 y north of it (+Z).</summary>
public class DodgeSpotTests
{
    private static readonly Vector3 Me = new(0, 0, 3);
    private static readonly Vector3 Away = new(0, 0, 1);

    private static Vector3? Spot(params Vector3[] traps) => DodgeSpot.Around(Me, Vector3.Zero, Away, 10, traps, 2, _ => true);

    [Fact]
    public void NothingInTheWayGoesStraightOut() => Assert.Equal(new Vector3(0, 0, 10), Spot());

    [Fact]
    public void ATrapOnTheLineIsGoneRound()
    {
        var trap = new Vector3(0, 0, 8);
        var spot = Assert.NotNull(Spot(trap));
        Assert.Equal(10, spot.Length(), 2);
        Assert.True(DodgeSpot.SegmentDistance(trap, Me, spot) >= 2);
    }

    [Fact]
    public void NoWayPastTheTrapsIsNull()
        => Assert.Null(Spot([.. Enumerable.Range(0, 72).Select(i => new Vector3(MathF.Sin(i * MathF.PI / 36), 0, MathF.Cos(i * MathF.PI / 36)) * 8)]));

    // Two chimeras 4 y apart: the Ram's Voice (9 y around the first) and the Dragon's Voice (safe within 8 y of the second).
    private static readonly DodgeSpot.Zone Ram = new(Vector3.Zero, 10, StayIn: false);
    private static DodgeSpot.Zone Dragon(float x) => new(new(x, 0, 0), 7, StayIn: true);

    [Fact]
    public void ASpotSafeFromBothVoices()
    {
        var spot = Assert.NotNull(DodgeSpot.Among(new(2, 0, 0), [Ram, Dragon(4)], [], 2, _ => true));
        Assert.True(spot.Length() >= 10);
        Assert.True(Vector3.Distance(spot, new(4, 0, 0)) <= 7);
    }

    [Fact]
    public void StandingSafeAlreadyStays()
        => Assert.Equal(new Vector3(10.5f, 0, 0), DodgeSpot.Among(new(10.5f, 0, 0), [Ram, Dragon(4)], [], 2, _ => true));

    [Fact]
    public void OnTopOfEachOtherThereIsNoSuchSpot()
        => Assert.Null(DodgeSpot.Among(new(2, 0, 0), [Ram, Dragon(1)], [], 2, _ => true));

    /// <summary>A wall the navmesh doesn't have, along x = 5: only a walk that goes round its end (z over 8) holds.</summary>
    private static bool Open(Vector3 a, Vector3 b) => a.X >= 5 == b.X >= 5 || (a.Z > 8 && b.Z > 8);

    [Fact]
    public void BackAgainstAWallTheWayOutIsPastTheCaster()
    {
        // A wall right behind us (z over 4): out of a 7 y blast on the other side or along it, never through it.
        var spot = Assert.NotNull(DodgeSpot.Among(Me, [new(Vector3.Zero, 7, StayIn: false)], [], 2, p => p.Z <= 4));
        Assert.True(spot.Length() >= 7);
        Assert.True(spot.Z <= 4);
        Assert.True(Vector3.Distance(spot, Me) < 8);
    }

    [Fact]
    public void APathThatStopsShortOrGoesRoundIsNoStraightWay()
    {
        Vector3 spot = new(0, 0, 10);
        Assert.True(DodgeSpot.Straight(Me, spot, [Me, new(0.5f, 0, 6), spot]));
        Assert.False(DodgeSpot.Straight(Me, spot, [Me, new(1.5f, 0, 6.5f)]));
        Assert.False(DodgeSpot.Straight(Me, spot, [new(8, 0, 3), new(8, 0, 10), spot]));
        Assert.False(DodgeSpot.Straight(Me, spot, []));
    }

    [Fact]
    public void ANearSpotThroughAWallLosesToAFartherOneWithAWay()
    {
        Vector3 through = new(8, 0, 3), round = new(8, 0, 12);
        Assert.Equal(round, DodgeSpot.Reachable(Me, [(through, [through]), (round, [new(4, 0, 10), new(7, 0, 10), round])], 60, Open));
    }

    [Fact]
    public void TheShortestWalkWinsNotTheNearestSpot()
    {
        Vector3 near = new(3, 0, 3), far = new(0, 0, 9);
        Assert.Equal(far, DodgeSpot.Reachable(Me, [(near, [new(0, 0, 20), near]), (far, [far])], 60, Open));
    }

    [Fact]
    public void AWalkLongerThanTheCastAllowsIsNoWay()
        => Assert.Null(DodgeSpot.Reachable(Me, [(new(0, 0, 53), [new(0, 0, 53)])], 40, Open));

    [Fact]
    public void NoWalkHoldsOrNoPathAtAll()
        => Assert.Null(DodgeSpot.Reachable(Me, [(new(8, 0, 3), [new(8, 0, 3)]), (new(3, 0, 3), [])], 60, Open));

    [Fact]
    public void WallsAreRespected() => Assert.Null(DodgeSpot.Around(Me, Vector3.Zero, Away, 10, [], 2, _ => false));

    [Fact]
    public void WalkingAwayFromATrapNextToUsIsFine() => Assert.False(DodgeSpot.Crosses(Me, new(0, 0, 10), [new(0, 0, 2)], 2));

    [Fact]
    public void WalkingOverATrapNextToUsIsNot() => Assert.True(DodgeSpot.Crosses(Me, new(0, 0, 10), [new(0, 0, 4)], 2));

    [Fact]
    public void A_walk_on_past_a_known_bump_is_refused()
    {
        DodgeSpot.Bump[] bumps = [new(new Vector3(5, 0, 0), Vector3.UnitX)];
        Assert.True(DodgeSpot.IntoBump(Vector3.Zero, new Vector3(10, 0, 0), bumps));
        Assert.True(DodgeSpot.IntoBump(new Vector3(5, 0, 0), new Vector3(9, 0, 2), bumps));
    }

    [Fact]
    public void A_walk_away_from_a_bump_beside_it_or_short_of_it_is_fine()
    {
        DodgeSpot.Bump[] bumps = [new(new Vector3(5, 0, 0), Vector3.UnitX)];
        Assert.False(DodgeSpot.IntoBump(new Vector3(5, 0, 0), new Vector3(-5, 0, 0), bumps));
        Assert.False(DodgeSpot.IntoBump(new Vector3(5, 0, 0), new Vector3(5, 0, 8), bumps));
        Assert.False(DodgeSpot.IntoBump(new Vector3(0, 0, 3), new Vector3(10, 0, 3), bumps));
        Assert.False(DodgeSpot.IntoBump(Vector3.Zero, new Vector3(5, 0, 0), bumps));
    }

    [Fact]
    public void The_heading_is_that_of_the_leg_being_walked()
    {
        Vector3[] path = [Vector3.Zero, new(10, 0, 0), new(10, 0, 10)];
        Assert.Equal(Vector3.UnitX, DodgeSpot.Heading(new Vector3(4, 0, 0.5f), path));
        Assert.Equal(Vector3.UnitZ, DodgeSpot.Heading(new Vector3(10.2f, 0, 6), path));
        Assert.Equal(Vector3.Zero, DodgeSpot.Heading(Vector3.Zero, []));
    }

    [Fact]
    public void Out_of_a_circle_with_the_back_to_the_gaze()
    {
        // The gaze from the west, a circle of 8 y around a monster just north of us: east is out of both.
        var gazer = new Vector3(-5, 0, 0);
        var spot = DodgeSpot.Among(Vector3.Zero, [new(new Vector3(0, 0, -3), 8.5f, StayIn: false)], [], 2f,
            s => DodgeSpot.BackTo(gazer, Vector3.Zero, s));
        Assert.NotNull(spot);
        Assert.True(spot!.Value.X > 0);
        Assert.True(Vector3.Distance(spot.Value, new Vector3(0, 0, -3)) >= 8.5f);
    }

    [Fact]
    public void Walking_past_the_gaze_isnt_looking_away()
    {
        Assert.False(DodgeSpot.BackTo(new Vector3(-5, 0, 0), Vector3.Zero, new Vector3(-9, 0, 1)));
        Assert.False(DodgeSpot.BackTo(new Vector3(-5, 0, 0), Vector3.Zero, new Vector3(0, 0, 5)));
        Assert.True(DodgeSpot.BackTo(new Vector3(-5, 0, 0), Vector3.Zero, new Vector3(3, 0, 5)));
    }
}
