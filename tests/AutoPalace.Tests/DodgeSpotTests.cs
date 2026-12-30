using System.Numerics;
using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

/// <summary>Dodge spots around a caster at the origin; we stand 3 y north of it (+Z).</summary>
public class DodgeSpotTests
{
    [Fact]
    public void Running_in_a_trap_form_goes_away_from_the_pack()
    {
        var spot = Assert.NotNull(DodgeSpot.RunFrom(Vector3.Zero, [new(2, 0, 0), new(2, 0, 2)], _ => true));
        Assert.True(spot.X < 0 && spot.Length() > 23);
    }

    [Fact]
    public void Cornered_it_runs_past_the_side_with_room()
    {
        // Walls behind and to the sides: only ahead is open, past them on the free side.
        var spot = Assert.NotNull(DodgeSpot.RunFrom(Vector3.Zero, [new(3, 0, 4)], p => p.Z > 6));
        Assert.True(spot.X < 0);
    }

    [Fact]
    public void Nowhere_to_run()
        => Assert.Null(DodgeSpot.RunFrom(Vector3.Zero, [new(2, 0, 0)], _ => false));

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

    [Theory]
    [InlineData(MathF.PI / 2, true)]
    [InlineData(-MathF.PI / 2, true)]
    [InlineData(0, false)]
    [InlineData(MathF.PI, false)]
    [InlineData(0.5f, false)]
    public void A_cast_at_a_flank_is_told_from_one_in_front_or_behind(float turned, bool sideways)
        => Assert.Equal(sideways, DodgeSpot.Sideways(3f + turned, 3f));

    [Fact]
    public void Behind_the_caster_is_on_the_edge_of_a_half_room_and_the_other_flank_is_free()
    {
        // Facing +Z, its left is +X.
        var left = DodgeSpot.Zone.Cone(Vector3.Zero, MathF.PI / 2, 60, 180, 0.5f);
        Assert.False(left.Safe(new(0, 0, -4)));
        Assert.False(left.Safe(new(4, 0, 0)));
        Assert.True(left.Safe(new(-1, 0, 2)));
    }

    [Theory]
    [InlineData(-0.7f, 7.8f, false)]
    [InlineData(-0.7f, -0.5f, false)]
    [InlineData(-0.7f, -1.8f, true)]
    [InlineData(5.8f, 7.8f, true)]
    public void A_charge_that_comes_back_misses_behind_its_start_and_beside_its_line(float x, float z, bool safe)
        => Assert.Equal(safe, DodgeSpot.Zone.Line(Vector3.Zero, 0, 15, 8, 1.5f).Safe(new(x, 0, z)));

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

    [Fact]
    public void ADodgeGoesToTheSideWithoutSleepers()
    {
        // The nearest way out is towards the sleeper.
        DodgeSpot.Zone blast = new(new(-2, 0, 0), 8, StayIn: false);
        DodgeSpot.Sleeper[] sleepers = [new(new(16, 0, 0), 11)];
        var plain = Assert.NotNull(DodgeSpot.Among(Vector3.Zero, [blast], [], 2, _ => true));
        Assert.True(DodgeSpot.Wakes(Vector3.Zero, plain, sleepers));
        var quiet = Assert.NotNull(DodgeSpot.AmongQuiet(Vector3.Zero, [blast], [], 2, _ => true, sleepers, 20));
        Assert.True(blast.Safe(quiet));
        Assert.False(DodgeSpot.Wakes(Vector3.Zero, quiet, sleepers));
        // No time for the longer walk: the cast comes first.
        Assert.Equal(plain, DodgeSpot.AmongQuiet(Vector3.Zero, [blast], [], 2, _ => true, sleepers, 6));
    }

    [Fact]
    public void AConeAndAWideBlastTogetherHaveOneSpotSafeFromBoth()
    {
        // Two Traverse Phorusrhacos side by side: one storms ahead (36 y, 130 degrees), the other all around it (20 y).
        var storm = DodgeSpot.Zone.Cone(new(5, 0, 0), -MathF.PI / 2, 36, 130, 0.5f);
        DodgeSpot.Zone gust = new(Vector3.Zero, 21, StayIn: false);
        var spot = Assert.NotNull(DodgeSpot.Among(new(-2, 0, 0), [gust, storm], [], 2, _ => true));
        Assert.True(gust.Safe(spot) && storm.Safe(spot));
    }

    [Theory]
    [InlineData("gl_fan120_1bxf", 120)]
    [InlineData("gl_fan060_y10_1bt", 60)]
    [InlineData("general_1bxf", null)]
    [InlineData(null, null)]
    public void AConeAngleComesFromItsMarker(string? marker, int? degrees) => Assert.Equal(degrees, DodgeSpot.FanDegrees(marker));

    // The Traverse Cliffmole's Head Butt, 120 degrees and 6 y, 90% of a tank's HP: from past its reach the walk round to its back went through it.
    [Fact]
    public void Clear_of_a_cone_in_front_we_stay_there()
    {
        var cone = DodgeSpot.Zone.Cone(Vector3.Zero, 0f, 6f, 120f, 0.5f);
        var (front, back, inside) = (new Vector3(0, 0, 9), new Vector3(0, 0, -4), new Vector3(0, 0, 3));
        Assert.Equal(front, DodgeSpot.KeepTo(cone, front, null));
        Assert.Equal(front, DodgeSpot.KeepTo(cone, front, back));
        Assert.Equal(front, DodgeSpot.KeepTo(cone, inside, front));
        Assert.Null(DodgeSpot.KeepTo(cone, inside, null));
    }

    // Two Forgiven Attachments, floor 66 of Pilgrim's Traverse: a step short of clear of the second Sewer Water, the walk to its
    // back went through 14 y of it in 2.2 s, and killed at 83% HP.
    [Theory]
    [InlineData(2.2f, true)]
    [InlineData(3f, false)]
    public void No_walk_round_to_its_back_without_the_time(float left, bool outOfTime)
        => Assert.Equal(outOfTime, DodgeSpot.OutOfTime(new(-283.3f, 0, 294.1f), new(-291.8f, 0, 307.3f - 0.2f), left, 6f));

    [Theory]
    [InlineData(true, true, 1f, true)]
    [InlineData(false, true, 0.83f, true)]
    [InlineData(false, true, 0.95f, false)]
    [InlineData(false, false, 0.3f, false)]
    public void Caught_in_an_area_where_it_kills(bool deep, bool hardAlone, float hp, bool kills)
        => Assert.Equal(kills, LastStandRule.CaughtKills(deep, hardAlone, hp));

    // Two Forgiven Riots facing each other, floor 62 of Pilgrim's Traverse: the half still to come from one, the half being cast by the other.
    [Fact]
    public void Between_two_halves_the_narrow_wedge_is_found_in_time()
    {
        const float turn = MathF.Tau / 256f;
        DodgeSpot.Zone[] halves =
        [
            DodgeSpot.Zone.Cone(new(217, 0, -378.8f), 51 * turn + MathF.PI / 2, 20f, 180f, 2.5f),
            DodgeSpot.Zone.Cone(new(227.7f, 0, -378.1f), 195 * turn + MathF.PI / 2, 20f, 180f, 1f),
        ];
        Vector3 me = new(222.4f, 0, -379.1f);
        var spot = Assert.NotNull(DodgeSpot.Among(me, halves, [], 2, _ => true));
        Assert.All(halves, h => Assert.True(h.Safe(spot)));
        Assert.InRange(Vector3.Distance(me, spot), 0, 12.1f);
    }

    [Fact]
    public void A_walk_to_no_place_in_particular_ends_off_the_traps()
    {
        Vector3 goal = new(10, 0, 0), trap = new(10.5f, 0, 0.5f);
        var spot = DodgeSpot.OffTraps(goal, [trap], 2.7f, _ => true);
        Assert.InRange(Vector3.Distance(trap, spot), 2.7f, 4.5f);
        Assert.Equal(goal, DodgeSpot.OffTraps(goal, [new(14, 0, 0)], 2.7f, _ => true));
        Assert.Equal(goal, DodgeSpot.OffTraps(goal, [trap], 2.7f, _ => false));
    }

    [Theory]
    [InlineData(0, -4, false)]   // behind it: on an arm
    [InlineData(0, 4, false)]
    [InlineData(-4, 0, false)]
    [InlineData(6, -6, true)]    // between two
    [InlineData(0, 41, true)]
    public void Between_the_arms_of_a_cross_is_safe(float x, float z, bool safe)
        => Assert.Equal(safe, DodgeSpot.Zone.Cross(Vector3.Zero, 0f, 40f, 10f, 0.5f).Safe(new(x, 0, z)));

    [Fact]
    public void Before_a_push_a_spot_with_room_around_it()
    {
        // Twintania's Clone, Turbine, as a player's recording had it: thrown from the first spot we came down in a Biting Wind.
        var boss = new Vector3(-597.9f, 0, -301f);
        (float X, float Z)[] at = [(-592.5f, -316.5f), (-586, -314), (-580, -300), (-586.5f, -297.5f), (-597.5f, -286.5f), (-597, -306), (-600, -320),
            (-614, -314), (-616.5f, -292.5f), (-620, -300), (-607.5f, -283.5f), (-614, -286), (-606, -297), (-600, -280), (-583.5f, -307.5f)];
        var winds = at.Select(w => new DodgeSpot.Zone(new Vector3(w.X, 0, w.Z), 5.5f, StayIn: false)).ToList();
        bool Good(Vector3 s) => DodgeSpot.LandsWell(s, boss, 15f, 20f, winds);

        Assert.False(Good(new(-600.9f, 0, -299.9f)));
        var spot = DodgeSpot.WithRoom(new(-600.9f, 0, -299.9f), boss, 5f, 12f, Good, winds);
        Assert.NotNull(spot);
        Assert.True(Good(spot.Value + new Vector3(0.4f, 0, 0)) && Good(spot.Value - new Vector3(0.4f, 0, 0)));
    }

    [Fact]
    public void AStepOffStaysInReachOfTheTarget()
    {
        // 8 y from it, reach 8.5: a step that keeps to it is there, and it's the full step.
        var spot = DodgeSpot.StepOff(new(8, 0, 0), Vector3.Zero, 8.5f, 6f, _ => true)!.Value;
        Assert.True(DodgeSpot.Flat(spot, Vector3.Zero) <= 8.5f);
        Assert.Equal(6f, DodgeSpot.Flat(spot, new(8, 0, 0)), 3);
    }

    [Theory]
    [InlineData(0.0, 4f, false, true)]
    [InlineData(4.0, 4f, false, true)]
    [InlineData(5.2, 2.2f, false, true)] // walked back into at 5.9 s
    [InlineData(11.4, 4f, false, false)]
    [InlineData(0.0, null, false, true)] // not there yet: it appeared a moment later, on the way back
    [InlineData(2.5, null, false, false)]
    [InlineData(1.0, 12f, false, false)]
    [InlineData(1.0, 4f, true, false)]
    public void WeStayAwayFromATwisterUntilItsGone(double past, float? nearest, bool nextComing, bool stays)
        => Assert.Equal(stays, Dungeons.BossTwister.Stays(past, nearest, nextComing));

    [Theory]
    [InlineData(-5f, 0f, true)]  // away from it
    [InlineData(5f, 0f, false)]  // through it
    [InlineData(0f, 5f, true)]   // past its side, no nearer than we are
    public void AWalkNextToATwisterOnlyLeadsAwayFromIt(float x, float z, bool clear)
        => Assert.Equal(clear, DodgeSpot.ClearOf(default, new(x, 0, z), [new(new(2.2f, 0, 0), 2.5f, StayIn: false)]));

    [Theory]
    [InlineData(0, true)]    // straight at it
    [InlineData(80, true)]
    [InlineData(95, true)]   // too close to call
    [InlineData(120, false)]
    [InlineData(180, false)]
    [InlineData(-120, false)]
    public void KnowsWhenAGazeIsStillInFrontOfUs(float degrees, bool faces)
        => Assert.Equal(faces, DodgeSpot.Faces(new(3, 0, 3), degrees * MathF.PI / 180f, new(3, 0, 8)));

    [Fact]
    public void AStepOffTakesTheGoodSideOrNone()
    {
        Assert.True(DodgeSpot.StepOff(new(8, 0, 0), Vector3.Zero, 8.5f, 6f, s => s.X > 9)!.Value.X > 9);
        Assert.Null(DodgeSpot.StepOff(new(8, 0, 0), Vector3.Zero, 8.5f, 6f, _ => false));
    }
    [Theory]
    [InlineData("gl_dnt_6005ar2", 60, 5f)]
    [InlineData("er_sicle_4010_n1", 40, 10f)]
    // Drawn at half its size: players 4 y away were safe, one at 8.7 y was hit.
    [InlineData("gl_sircle_6010bf", 30, 5f)]
    [InlineData("general_1bf", 10, null)]
    [InlineData(null, 30, null)]
    public void The_safe_middle_is_in_a_donuts_marker(string? marker, float range, float? hole) => Assert.Equal(hole, DodgeSpot.DonutHole(marker, range));

    [Theory]
    [InlineData(4, true)]
    [InlineData(4.8f, false)]
    [InlineData(20, false)]
    [InlineData(61, true)]
    public void A_donut_is_safe_in_its_middle_and_past_its_edge(float x, bool safe)
        => Assert.Equal(safe, DodgeSpot.Zone.Donut(Vector3.Zero, 5, 60, 0.5f).Safe(new(x, 0, 0)));

    [Fact]
    public void Out_of_a_circle_is_not_through_the_donut_around_us()
    {
        var donut = DodgeSpot.Zone.Donut(Vector3.Zero, 5, 60, 0.5f);
        DodgeSpot.Zone circle = new(new(3, 0, 0), 8.5f, StayIn: false);
        Assert.Null(DodgeSpot.Among(new(3, 0, 0), [donut, circle], [], 2, _ => true));
        Assert.True(donut.Crosses(new(3, 0, 0), new(12, 0, 0)) || !donut.Safe(new(12, 0, 0)));
    }
}
