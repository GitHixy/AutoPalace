using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

public class BestiaryTests
{
    [Theory]
    [InlineData("untelegraphed backward conal AoE with quick cast; only used when someone is behind", true)]
    [InlineData("untelegraphed conal AoE - don't stand in front", false)]
    [InlineData("telegraphed large frontal 180 degree AoE, immediately followed by an untelegraphed large backward 180 degree AoE", false)]
    public void ABackwardConeIsDodgedFromTheFront(string note, bool backward)
        => Assert.Equal(backward, new BeastAbility { Warning = "directional", Note = note }.Backward);
}
