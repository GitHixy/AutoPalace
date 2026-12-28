using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class ClemencyRuleTests
{
    [Theory]
    [InlineData(0.45f, 8000u, 2, 1.2f, 40f, true)]
    [InlineData(0.45f, 8000u, 2, 1.2f, 1f, false)] // a potion is about to be ready
    [InlineData(0.45f, 8000u, 1, 0.1f, 40f, false)] // the fight is about over
    [InlineData(0.30f, 8000u, 1, 0.1f, 1f, true)] // too low to wait for anything
    [InlineData(0.60f, 8000u, 3, 2.5f, 40f, false)]
    [InlineData(0.30f, 1500u, 3, 2.5f, 40f, false)] // no MP
    [InlineData(0.30f, 8000u, 0, 0f, 40f, false)]
    [InlineData(0.45f, 8000u, 2, 1.2f, float.PositiveInfinity, true)] // no potions at all
    public void Heals_when_low_and_nothing_cheaper_is_ready(float hp, uint mp, int onUs, float enemyHp, float potionIn, bool heals)
        => Assert.Equal(heals, ClemencyRule.Worth(hp, mp, onUs, enemyHp, potionIn));
}
