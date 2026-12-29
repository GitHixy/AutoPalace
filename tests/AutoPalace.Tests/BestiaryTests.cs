using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

public class BestiaryTests
{
    [Theory]
    [InlineData("untelegraphed huge 180 degree AoE to both sides - first  left side, then right side immediately after", 1)]
    [InlineData("untelegraphed huge 180 degree AoE to both sides - first  right side, then left side immediately after", -1)]
    [InlineData("wide line AoEs down both sides of the arena with late telegraph - get IN", 0)]
    [InlineData("untelegraphed conal AoE - don't stand in front", 0)]
    public void The_half_of_the_room_hit_first_is_read_from_the_note(string note, int side)
        => Assert.Equal(side, new BeastAbility { Warning = "directional", Note = note }.FirstSide);

    [Theory]
    [InlineData("untelegraphed backward conal AoE with quick cast; only used when someone is behind", true)]
    [InlineData("untelegraphed conal AoE - don't stand in front", false)]
    [InlineData("telegraphed large frontal 180 degree AoE, immediately followed by an untelegraphed large backward 180 degree AoE", false)]
    public void ABackwardConeIsDodgedFromTheFront(string note, bool backward)
        => Assert.Equal(backward, new BeastAbility { Warning = "directional", Note = note }.Backward);
}
