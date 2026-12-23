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

    private static Vector3? Fewest(Func<Vector3, bool> walkable, params Vector3[] traps)
        => DodgeSpot.AroundOrFewestTraps(Me, Vector3.Zero, Away, [10, 5], traps, 2, walkable);

    [Fact]
    public void A_closer_spot_is_taken_when_every_far_one_passes_a_trap()
    {
        // A row of traps 9 y out, all the way across.
        var row = Enumerable.Range(-12, 25).Select(x => new Vector3(x, 0, 9)).Concat([new(-9, 0, 5), new(9, 0, 5), new(-9, 0, 3), new(9, 0, 3)]).ToArray();
        Assert.Equal(5, Assert.NotNull(Fewest(_ => true, row)).Length(), 2);
    }

    [Fact]
    public void With_no_clean_walk_the_one_past_the_fewest_traps_is_taken()
    {
        // Only straight out and 45 degrees to a side are open: two traps on the first, one on the other.
        bool Open(Vector3 s) => s.Length() > 9 && (MathF.Abs(s.X) < 0.1f || MathF.Abs(MathF.Abs(s.X) - s.Z) < 0.1f && s.X > 0);
        var spot = Assert.NotNull(Fewest(Open, new(0, 0, 6), new(0, 0, 9), new(7, 0, 7)));
        Assert.True(spot.X > 5);
    }

    [Theory]
    [InlineData(4, 4)]
    [InlineData(50, 10)]
    [InlineData(-1, 0)]
    public void Along_a_walk_stops_at_its_end(float yalms, float x)
        => Assert.Equal(x, DodgeSpot.Along(Vector3.Zero, new Vector3(10, 0, 0), yalms).X, 3);

    [Fact]
    public void Nothing_walkable_gives_no_spot() => Assert.Null(Fewest(_ => false, new Vector3(0, 0, 6)));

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

    // Facing north (+Z): 20 y long and 2 y wide, with half a yalm to spare.
    [Theory]
    [InlineData(0.8f, 10, false)]
    [InlineData(1.4f, 10, false)]
    [InlineData(1.6f, 10, true)]
    [InlineData(0, 21, true)]
    [InlineData(0, -0.3f, false)]
    [InlineData(0, -1, true)]
    public void ALineReachesOnlyWhatIsInFrontOfIt(float x, float z, bool safe)
        => Assert.Equal(safe, DodgeSpot.Zone.Line(Vector3.Zero, 0, 20, 2, 0.5f).Safe(new(x, 0, z)));

    [Theory]
    [InlineData(0, 5, false)]
    [InlineData(4, 1, true)]
    [InlineData(4, 2.6f, false)]
    [InlineData(0, 7, true)]
    [InlineData(0, -2, true)]
    public void AConeReachesOnlyItsOwnAngle(float x, float z, bool safe)
        => Assert.Equal(safe, DodgeSpot.Zone.Cone(Vector3.Zero, 0, 6, 120, 0.5f).Safe(new(x, 0, z)));

    [Theory]
    [InlineData(4.4f, true)]
    [InlineData(5f, false)]
    [InlineData(0.5f, false)]
    public void A_push_from_near_the_middle_lands_inside_the_arena(float fromMiddle, bool well)
        => Assert.Equal(well, DodgeSpot.LandsWell(new(fromMiddle, 0, 0), Vector3.Zero, 15, 20, []));

    [Fact]
    public void Before_a_push_the_nearest_spot_not_thrown_through_a_hazard()
    {
        DodgeSpot.Zone wind = new(new(12, 0, 0), 5.5f, StayIn: false);
        bool Good(Vector3 s) => DodgeSpot.LandsWell(s, Vector3.Zero, 15, 20, [wind]);
        Assert.False(Good(new(4, 0, 0)));
        var spot = DodgeSpot.Nearest(new(9, 0, 0), 17, Good);
        Assert.NotNull(spot);
        Assert.True(Good(spot.Value));
        Assert.Null(DodgeSpot.Nearest(new(9, 0, 0), 2, Good));
    }

    [Theory]
    [InlineData(11, 0, -6, true)]     // past the caster, through its cone
    [InlineData(11, 14, 14, false)]   // farther out
    [InlineData(4, 0, 2, true)]       // from inside it to inside it
    [InlineData(4, 0, 12, false)]     // out of it
    public void A_walk_into_a_cone_being_cast(float fromZ, float toX, float toZ, bool into)
    {
        // The Look: 150 degrees, 8 y, from a caster looking at us.
        var look = DodgeSpot.Zone.Cone(Vector3.Zero, 0, 8, 150, 0.5f);
        Assert.Equal(into, DodgeSpot.WalksInto(look, new(0, 0, fromZ), new(toX, 0, toZ)));
    }

    [Fact]
    public void Cover_past_a_trap_is_reached_with_a_turn()
    {
        // Hiding from Quake, straight over an Impeding Trap.
        Vector3 trap = new(0, 0, 6), cover = new(0, 0, 12);
        var way = DodgeSpot.OneTurn(Vector3.Zero, [cover], 20, [trap], 2.2f, (_, _) => true);
        Assert.NotNull(way);
        Assert.Equal(cover, way.Value.Goal);
        Assert.False(DodgeSpot.Crosses(Vector3.Zero, way.Value.Turn, [trap], 2.2f));
        Assert.False(DodgeSpot.Crosses(way.Value.Turn, cover, [trap], 2.2f));
        Assert.Null(DodgeSpot.OneTurn(Vector3.Zero, [cover], 12, [trap], 2.2f, (_, _) => true));
        Assert.Null(DodgeSpot.OneTurn(Vector3.Zero, [cover], 20, [trap], 2.2f, (_, _) => false));
    }

    [Fact]
    public void A_puddle_on_the_straight_walk_is_gone_round()
    {
        // Four Biting Winds and where we stood at a Turbine in a replay, from the middle of the arena.
        DodgeSpot.Zone[] winds = [.. new Vector3[] { new(-3, 0, 6), new(6, 0, -3), new(-2.5f, 0, -13.5f), new(-13.5f, 0, -2.5f) }
            .Select(w => new DodgeSpot.Zone(w, 5.5f, StayIn: false))];
        bool Good(Vector3 s) => DodgeSpot.LandsWell(s, Vector3.Zero, 15, 20, winds);
        var from = new Vector3(3.9f, 0, -8);
        var way = DodgeSpot.WayTo(from, Vector3.Zero, 5, 16, Good, winds);
        Assert.NotNull(way);
        Assert.Equal(2, way.Count);
        Assert.True(Good(way[1]));
        Assert.All(winds, w => Assert.True(DodgeSpot.SegmentDistance(w.Center, way[0], way[1]) >= 5.4f));
        Assert.Null(DodgeSpot.WayTo(from, Vector3.Zero, 5, 4, Good, winds));
    }

    [Fact]
    public void Out_of_a_gaze_cone_by_its_side_within_melee_range()
    {
        var front = new Vector3(0, 0, 3.8f);
        var cone = DodgeSpot.Zone.Cone(Vector3.Zero, 0, 8, 120, 0.5f);
        var spot = DodgeSpot.Among(front, [cone], [], 2, s => s.Length() <= 5);
        Assert.False(cone.Safe(front));
        Assert.NotNull(spot);
        Assert.True(cone.Safe(spot.Value));
        Assert.InRange(Vector3.Distance(front, spot.Value), 1, 6);
    }

    [Fact]
    public void ALineTurnsWithTheCaster()
    {
        var east = DodgeSpot.Zone.Line(Vector3.Zero, MathF.PI / 2, 20, 2, 0.5f);
        Assert.False(east.Safe(new(10, 0, 0)));
        Assert.True(east.Safe(new(0, 0, 10)));
    }

    // Floor 33: the gaze from the east, the Shabti's Death's Door from the west with us in it.
    [Fact]
    public void OutOfALineWithOurBackToAGaze()
    {
        Vector3 gazer = new(379.9f, 0, -359.9f), shabti = new(376.1f, 0, -359.6f), me = new(377.5f, 0, -359.6f);
        var line = DodgeSpot.Zone.Line(shabti, MathF.PI / 2, 20, 2, 0.5f);
        Assert.False(line.Safe(me));
        var spot = Assert.NotNull(DodgeSpot.Among(me, [line], [], 2, s => DodgeSpot.BackTo(gazer, me, s)));
        Assert.True(line.Safe(spot));
        Assert.True(Vector3.Distance(me, spot) <= 3);
    }

    [Theory]
    [InlineData("gl_fan120_1bxf", 120)]
    [InlineData("gl_fan060_y10_1bt", 60)]
    [InlineData("general_1bxf", null)]
    [InlineData(null, null)]
    public void AConeAngleComesFromItsMarker(string? marker, int? degrees) => Assert.Equal(degrees, DodgeSpot.FanDegrees(marker));
}
