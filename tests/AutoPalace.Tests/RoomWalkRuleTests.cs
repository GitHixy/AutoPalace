using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

/// <summary>When the walk to another room stops for what is in it.</summary>
public class RoomWalkRuleTests
{
    [Theory]
    [InlineData(24f, true, true)]
    [InlineData(6f, true, true)]
    [InlineData(26f, true, false)]
    [InlineData(10f, false, false)] // behind a wall
    public void Stops_for_a_monster_in_sight(float distance, bool seen, bool stops)
        => Assert.Equal(stops, RoomWalkRule.Found(distance, seen, mapHidden: false, feared: true));

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void With_the_map_hidden_only_for_one_we_go_for(bool feared, bool stops)
        => Assert.Equal(stops, RoomWalkRule.Found(20f, true, mapHidden: true, feared));
}
