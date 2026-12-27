using System.Numerics;
using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class StepSearchTests
{
    private readonly record struct Wall(Vector2 A, Vector2 B);

    private static readonly Vector3 Caster = new(0, 0, -10);

    private static bool Cuts(Wall w, Vector3 from, Vector3 to)
    {
        static float Side(Vector2 a, Vector2 b, Vector2 p) => (b.X - a.X) * (p.Y - a.Y) - (b.Y - a.Y) * (p.X - a.X);
        Vector2 p = new(from.X, from.Z), q = new(to.X, to.Z);
        return Side(w.A, w.B, p) * Side(w.A, w.B, q) <= 0 && Side(p, q, w.A) * Side(p, q, w.B) <= 0;
    }

    private static StepSearch Search(Wall[] walls, float reach = 60, float edge = 30, Func<Vector3, float>? cost = null, Vector3? goal = null) => new(Vector3.Zero, reach,
        (a, b) => MathF.Abs(b.X) > edge || MathF.Abs(b.Z) > edge || walls.Any(w => Cuts(w, a, b)) ? null : (b, cost?.Invoke(b) ?? 1f),
        spot => goal is { } g ? Vector3.Distance(g, spot) < 2.5f : walls.Any(w => Cuts(w, Caster, spot)), goal);

    private static void Holds(Wall[] walls, List<Vector3> path)
    {
        var at = Vector3.Zero;
        foreach (var next in path)
        {
            Assert.DoesNotContain(walls, w => Cuts(w, at, next));
            at = next;
        }
        Assert.Contains(walls, w => Cuts(w, Caster, at));
    }

    [Fact]
    public void Cover_right_behind_a_wall_is_reached_round_its_end()
    {
        Wall[] walls = [new(new(-9, 1.1f), new(5, 1.1f))];
        var search = Search(walls);
        Assert.True(search.Run(() => false));
        Holds(walls, search.Path!);
        Assert.True(search.Path!.Max(p => p.X) > 5);
    }

    [Theory]
    [InlineData(5f, true)]
    [InlineData(3f, false)]
    public void Between_two_traps_only_when_there_is_room(float gap, bool passes)
    {
        // A corridor 8 y wide with a trap on either side of its middle.
        const float clearance = 1.8f;
        var goal = new Vector3(0, 0, 20);
        Vector3[] traps = [new(-gap / 2, 0, 10), new(gap / 2, 0, 10)];
        var search = new StepSearch(Vector3.Zero, 100,
            (a, b) => MathF.Abs(b.X) > gap / 2 + 1 || MathF.Abs(b.Z) > 30 || DodgeSpot.Crosses(a, b, traps, clearance) ? null : (b, 1f),
            spot => Vector3.Distance(goal, spot) < 2.5f, goal);
        Assert.True(search.Run(() => false));
        Assert.Equal(passes, search.Path != null);
        var at = Vector3.Zero;
        foreach (var next in search.Path ?? [])
        {
            Assert.False(DodgeSpot.Crosses(at, next, traps, clearance));
            at = next;
        }
    }

    [Theory]
    [InlineData(20f, true)]
    [InlineData(-10f, false)]   // the other side is a lot longer: past them instead
    public void Traps_all_along_one_side_of_a_room_send_us_round_the_other(float extra, bool found)
    {
        // A block in the middle of a room, three possible traps in the passage on its right and none on its left.
        var goal = new Vector3(0, 0, 30);
        Vector3[] traps = [new(10, 0, 10), new(10, 0, 14), new(10, 0, 18)];
        const float past = 40f;
        var search = new StepSearch(Vector3.Zero, past + extra,
            (a, b) => MathF.Abs(b.X) > 12 || b.Z is < -4 or > 34 || (MathF.Abs(b.X) < 8 && b.Z is > 6 and < 24)
                      || DodgeSpot.Crosses(a, b, traps, 2.2f) ? null : (b, 1f),
            spot => Vector3.Distance(goal, spot) < 2.5f, goal);
        Assert.True(search.Run(() => false));
        Assert.Equal(found, search.Path != null);
        if (found) Assert.True(search.Path!.Min(p => p.X) <= -8);
    }

    [Fact]
    public void A_closed_room_has_no_cover_outside_it()
    {
        Wall[] walls = [new(new(-15, 9), new(15, 9)), new(new(-15, -15), new(15, -15)), new(new(-15, -15), new(-15, 9)), new(new(15, -15), new(15, 9))];
        var search = Search(walls);
        Assert.True(search.Run(() => false));
        Assert.Null(search.Path);
    }

    [Fact]
    public void Out_through_the_door_and_to_the_side_of_it()
    {
        Wall[] walls = [new(new(-15, 9), new(-2.5f, 9)), new(new(2.5f, 9), new(15, 9)), new(new(-15, -15), new(-15, 9)), new(new(15, -15), new(15, 9)), new(new(-15, -15), new(15, -15))];
        var search = Search(walls);
        Assert.True(search.Run(() => false));
        Holds(walls, search.Path!);
        Assert.True(search.Path![^1].Z > 9);
    }

    [Fact]
    public void Cover_too_far_for_the_time_left_is_none()
    {
        Wall[] walls = [new(new(-40, 12), new(8, 12))];
        Assert.True(Search(walls, reach: 60).Run(() => false));
        var search = Search(walls, reach: 10);
        Assert.True(search.Run(() => false));
        Assert.Null(search.Path);
    }

    [Fact]
    public void In_slices_it_finds_the_same_walk()
    {
        Wall[] walls = [new(new(-9, 1.1f), new(5, 1.1f))];
        StepSearch whole = Search(walls), sliced = Search(walls);
        whole.Run(() => false);
        var slices = 1;
        while (!sliced.Run(() => true)) slices++;
        Assert.True(slices > 10);
        Assert.Equal(whole.Path, sliced.Path);
    }

    [Fact]
    public void A_known_goal_is_found_round_a_wall_with_less_looking()
    {
        Wall[] walls = [new(new(-6, 8), new(6, 8))];
        Vector3 goal = new(0, 0, 20);
        StepSearch aimed = Search(walls, goal: goal), blind = new(Vector3.Zero, 60, (a, b) => walls.Any(w => Cuts(w, a, b)) ? null : (b, 1f), s => Vector3.Distance(goal, s) < 2.5f);
        aimed.Run(() => false);
        blind.Run(() => false);
        var at = Vector3.Zero;
        foreach (var next in aimed.Path!)
        {
            Assert.DoesNotContain(walls, w => Cuts(w, at, next));
            at = next;
        }
        Assert.True(Vector3.Distance(at, goal) < 2.5f);
        Assert.True(aimed.Looked < blind.Looked / 2);
    }

    [Fact]
    public void Every_stop_kept_leads_round_a_wall_nothing_shows()
    {
        // Known only from running into it: each round walks the way found until the wall stops it.
        Wall hidden = new(new(-5, 5), new(5, 5));
        Vector3 goal = new(0, 0, 14), at = Vector3.Zero;
        List<DodgeSpot.Bump> bumps = [];
        for (var round = 0; round < 12; round++)
        {
            StepSearch search = new(at, 80, (a, b) => DodgeSpot.ThroughBump(a, b, bumps) ? null : (b, 1f), s => Vector3.Distance(goal, s) < 2.5f, goal);
            search.Run(() => false);
            var stopped = false;
            foreach (var next in search.Path!)
            {
                if (Cuts(hidden, at, next))
                {
                    var way = Vector3.Normalize(next - at);
                    at += way * MathF.Max(0f, (5f - at.Z) / way.Z - 0.6f / way.Z);
                    bumps.Add(new(at, way));
                    stopped = true;
                    break;
                }
                at = next;
            }
            if (!stopped) break;
        }
        Assert.True(Vector3.Distance(at, goal) < 2.5f);
    }

    [Fact]
    public void Open_ground_leaves_no_needless_turns()
    {
        Wall[] walls = [new(new(14, -5), new(14, 25))];
        var search = Search(walls);
        search.Run(() => false);
        Holds(walls, search.Path!);
        Assert.InRange(search.Path!.Count, 1, 4);
    }

    [Fact]
    public void A_costly_way_is_left_for_a_longer_open_one()
    {
        // The wall's near end is beside a sleeping pack, the far one isn't.
        Wall[] walls = [new(new(-7, 3), new(5, 3))];
        var search = Search(walls, cost: p => p.X > 3 ? 11 : 1);
        search.Run(() => false);
        Holds(walls, search.Path!);
        Assert.True(search.Path!.Min(p => p.X) < -7);
    }

    [Theory]
    [InlineData(0, 0, 0, 2, true)]      // on ahead
    [InlineData(0, 0, 2, 0, false)]     // along it
    [InlineData(0, 0, 0, -2, false)]    // back
    [InlineData(0, -1, 0, 1, true)]     // past it from a step before
    [InlineData(3, 0, 3, 2, false)]     // beside it
    public void What_stopped_a_walk_is_a_wall_across_it(float x, float z, float toX, float toZ, bool through)
        => Assert.Equal(through, DodgeSpot.ThroughBump(new(x, 0, z), new(toX, 0, toZ), [new(Vector3.Zero, Vector3.UnitZ)]));
}
