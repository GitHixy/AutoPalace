using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class CofferDetourTests
{
    [Theory]
    [InlineData(20f, 20f, 38f, false, true)]   // nearly on the path
    [InlineData(20f, 20f, 38f, true, true)]    // even in a hurry
    [InlineData(18f, 40f, 38f, false, true)]   // 20 y more
    [InlineData(18f, 40f, 38f, true, false)]   // too much in a hurry
    [InlineData(28f, 60f, 35f, false, false)]  // the other way
    public void Only_a_short_detour(float toCoffer, float cofferToExit, float toExit, bool hurry, bool worth)
        => Assert.Equal(worth, CofferDetour.Worth(toCoffer, cofferToExit, toExit, hurry));

    [Theory]
    [InlineData(false, true, 7, false)]  // Orthos 14: seven coffers in a room just cleared, seven minutes ahead
    [InlineData(false, true, 1, true)]
    [InlineData(false, false, 0, false)]
    [InlineData(true, false, 20, true)]
    public void A_long_floor_is_no_hurry_with_time_on_the_set(bool deep, bool overdue, int minutes, bool hurry)
        => Assert.Equal(hurry, CofferDetour.Hurry(deep, overdue, System.TimeSpan.FromMinutes(minutes)));

    [Theory]
    [InlineData(12f, false, true)]
    [InlineData(12f, true, false)]
    [InlineData(4f, true, true)]
    [InlineData(20f, false, false)]
    public void Before_the_way_out_is_in_sight_there_and_back_counts(float toCoffer, bool hurry, bool worth)
        => Assert.Equal(worth, CofferDetour.Worth(toCoffer, null, null, hurry));
}
