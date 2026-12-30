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
        => Assert.Equal(stops, RoomWalkRule.Found(distance, seen));
}
