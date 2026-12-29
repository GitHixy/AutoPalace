using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class DependencyTests
{
    [Theory]
    [InlineData("MappingTheRealm,vnavmesh", "vnavmesh")]   // it leaves the walking to vnavmesh while both are on
    [InlineData("BossMod,MappingTheRealm", "MappingTheRealm")]
    [InlineData("BossMod,Palantir", null)]
    public void Either_walker_will_do(string loaded, string? used)
        => Assert.Equal(used, AutoPalace.Ipc.Dependency.FirstOf(["vnavmesh", "MappingTheRealm"], loaded.Split(',')));
}

public class CofferDetourTests
{
    [Theory]
    [InlineData(57, 51, 1, 8f, 1f, true)]
    [InlineData(57, 51, 1, 12f, 1f, false)]
    [InlineData(57, 51, 1, 8f, 0.9f, false)]  // some blow up
    [InlineData(57, 51, 0, 8f, 1f, false)]    // no room for a stone
    [InlineData(44, 51, 1, 8f, 1f, false)]
    [InlineData(57, 0, 1, 8f, 1f, false)]
    public void Late_silver_only_next_to_us_and_with_room_for_a_stone(int floor, int from, int free, float distance, float hp, bool worth)
        => Assert.Equal(worth, SilverRule.WorthItLate(floor, from, free, distance, hp));

    [Theory]
    [InlineData(false, true, false, true)]
    [InlineData(true, false, false, true)]
    [InlineData(false, true, true, false)]
    [InlineData(false, false, false, false)]
    public void Stuck_once_the_other_coffers_are_still_opened(bool guards, bool stuck, bool hurry, bool ours)
        => Assert.Equal(ours, CofferDetour.OursToOpen(guards, stuck, hurry));

    [Theory]
    [InlineData(true, 40f, 1f, false, true)]
    [InlineData(false, 10f, 1f, false, false)]   // not on these floors
    [InlineData(true, 10f, 0.9f, false, false)]  // it could blow up for 70%
    [InlineData(true, 10f, 1f, true, false)]     // no time
    [InlineData(true, 50f, 1f, false, false)]    // too far
    public void ASilverCofferOffTheWay(bool hunting, float distance, float hp, bool late, bool worth)
        => Assert.Equal(worth, SilverRule.WorthTheWalk(hunting, distance, hp, late));

    [Theory]
    [InlineData(6, true, 3, false)]    // no magicite this low
    [InlineData(7, true, 1, true)]
    [InlineData(30, true, 3, true)]
    [InlineData(16, true, 0, false)]   // no room for one
    [InlineData(16, false, 3, false)]  // not a climb: it would never be used
    [InlineData(31, false, 0, true)]   // for the aetherpool
    [InlineData(61, true, 3, false)]
    public void Silver_off_the_way_for_the_aetherpool_or_a_stone(int floor, bool climbing, int free, bool hunting)
        => Assert.Equal(hunting, SilverRule.Hunting(floor, (31, 60), (7, 30), climbing, free));

    [Fact]
    public void A_dungeon_that_hunts_no_stones()
        => Assert.False(SilverRule.Hunting(16, (31, 60), (0, 0), true, 3));

    [Theory]
    [InlineData(20f, 20f, 38f, false, true)]   // nearly on the path
    [InlineData(20f, 20f, 38f, true, true)]    // even in a hurry
    [InlineData(18f, 40f, 38f, false, true)]   // 20 y more
    [InlineData(18f, 40f, 38f, true, false)]   // too much in a hurry
    [InlineData(28f, 60f, 35f, false, false)]  // the other way
    public void Only_a_short_detour(float toCoffer, float cofferToExit, float toExit, bool hurry, bool worth)
        => Assert.Equal(worth, CofferDetour.Worth(toCoffer, cofferToExit, toExit, hurry));

    [Theory]
    [InlineData(true, 11, false)] // a deep floor with minutes left: the gold one by the way out is worth it
    [InlineData(true, 4, true)]
    [InlineData(false, 0, false)]
    public void Gold_by_the_way_out_waits_for_the_clock_not_the_depth(bool deepOrLate, int minutes, bool hurry)
        => Assert.Equal(hurry, CofferDetour.HurryForGold(deepOrLate, System.TimeSpan.FromMinutes(minutes)));

    [Theory]
    [InlineData(false, true, 7, false)]
    [InlineData(false, true, 4, true)]
    [InlineData(false, false, 0, false)]
    [InlineData(true, false, 20, true)]
    public void A_long_floor_is_no_hurry_with_time_on_the_set(bool deep, bool late, int minutes, bool hurry)
        => Assert.Equal(hurry, CofferDetour.Hurry(deep, late, System.TimeSpan.FromMinutes(minutes)));

    [Theory]
    [InlineData(155, 0, 10, true)]
    [InlineData(155, 1, 10, false)]  // one for the boss already
    [InlineData(155, 0, 4, false)]   // no time
    [InlineData(95, 0, 10, false)]   // not on these floors
    public void A_Steel_for_the_boss(int floor, int steel, int minutes, bool wanted)
        => Assert.Equal(wanted, CofferDetour.SteelWanted((101, 179), floor, steel, System.TimeSpan.FromMinutes(minutes)));

    [Fact]
    public void A_wanted_coffer_is_worth_a_longer_walk()
        => Assert.True(CofferDetour.Worth(28f, 60f, 45f, hurry: false, wanted: true));

    [Theory]
    [InlineData(25, true)]
    [InlineData(9, false)]
    public void Gold_farther_off_only_with_plenty_of_time(double minutes, bool plenty)
        => Assert.Equal(plenty, CofferDetour.Plenty(System.TimeSpan.FromMinutes(minutes)));

    [Theory]
    [InlineData(false, 12, 70f, 1f, true)]
    [InlineData(false, 9, 70f, 1f, false)]    // no time
    [InlineData(false, 12, 85f, 1f, false)]   // too far
    [InlineData(false, 12, 70f, 0.7f, false)] // hurt
    [InlineData(true, 12, 70f, 0.95f, true)]
    [InlineData(true, 12, 70f, 0.85f, false)] // hurt, for a deep floor
    public void Gold_in_another_room(bool deep, double minutes, float distance, float hp, bool fetched)
        => Assert.Equal(fetched, CofferDetour.Far(deep, System.TimeSpan.FromMinutes(minutes), distance, hp));

    [Theory]
    [InlineData(95f, 0, true)]
    [InlineData(105f, 0, false)]
    [InlineData(60f, 1, false)]
    public void Only_a_short_way_that_wakes_no_one(float walk, int woken, bool worth)
        => Assert.Equal(worth, CofferDetour.FarWayWorth(walk, woken));

    [Theory]
    [InlineData(2, 8, 4f, true)]
    [InlineData(3, 8, 4f, false)]    // taken: three again
    [InlineData(2, 200, 4f, false)]
    [InlineData(2, 8, 40f, false)]
    public void The_coffer_a_pomander_was_used_for_is_gone_back_to(int held, double seconds, float away, bool owed)
        => Assert.Equal(owed, CofferDetour.Owed(held, seconds, away));

    [Theory]
    [InlineData(12f, false, true)]
    [InlineData(12f, true, false)]
    [InlineData(4f, true, true)]
    [InlineData(20f, false, false)]
    public void Before_the_way_out_is_in_sight_there_and_back_counts(float toCoffer, bool hurry, bool worth)
        => Assert.Equal(worth, CofferDetour.Worth(toCoffer, null, null, hurry));

    [Theory]
    [InlineData(2, 50, 70, 12, 0.9f, true)]
    [InlineData(1, 50, 70, 12, 0.9f, true)]
    [InlineData(3, 50, 70, 12, 0.9f, false)]
    [InlineData(2, 71, 70, 12, 0.9f, false)]
    [InlineData(1, 5, 0, 12, 0.9f, false)]   // a dungeon where it isn't done
    [InlineData(2, 50, 70, 8, 0.9f, false)]
    [InlineData(2, 50, 70, 12, 0.6f, false)]
    public void Gold_with_guards_and_the_way_out_open(int guards, int floor, int upTo, double minutes, float hp, bool worth)
        => Assert.Equal(worth, CofferDetour.GuardsWorth(guards, floor, upTo, System.TimeSpan.FromMinutes(minutes), hp));
}
