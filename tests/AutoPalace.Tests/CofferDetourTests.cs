using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class CofferDetourTests
{
    [Theory]
    [InlineData(true, 40f, 1f, false, true)]
    [InlineData(false, 10f, 1f, false, false)]   // not on these floors
    [InlineData(true, 10f, 0.9f, false, false)]  // it could blow up for 70%
    [InlineData(true, 10f, 1f, true, false)]     // no time
    [InlineData(true, 50f, 1f, false, false)]    // too far
    public void ASilverCofferOffTheWay(bool hunting, float distance, float hp, bool late, bool worth)
        => Assert.Equal(worth, SilverRule.WorthTheWalk(hunting, distance, hp, late));

    [Theory]
    [InlineData(20f, 20f, 38f, false, true)]   // nearly on the path
    [InlineData(20f, 20f, 38f, true, true)]    // even in a hurry
    [InlineData(18f, 40f, 38f, false, true)]   // 20 y more
    [InlineData(18f, 40f, 38f, true, false)]   // too much in a hurry
    [InlineData(28f, 60f, 35f, false, false)]  // the other way
    public void Only_a_short_detour(float toCoffer, float cofferToExit, float toExit, bool hurry, bool worth)
        => Assert.Equal(worth, CofferDetour.Worth(toCoffer, cofferToExit, toExit, hurry));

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
    [InlineData(12f, false, true)]
    [InlineData(12f, true, false)]
    [InlineData(4f, true, true)]
    [InlineData(20f, false, false)]
    public void Before_the_way_out_is_in_sight_there_and_back_counts(float toCoffer, bool hurry, bool worth)
        => Assert.Equal(worth, CofferDetour.Worth(toCoffer, null, null, hurry));
}
