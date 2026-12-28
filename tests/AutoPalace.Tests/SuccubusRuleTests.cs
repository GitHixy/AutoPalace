using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class SuccubusRuleTests
{
    [Theory]
    [InlineData("Ranged", 180_000, 29_000, true)]
    [InlineData("Caster", 180_000, 29_000, true)]
    [InlineData("Melee", 180_000, 29_000, true)]
    [InlineData("Tank", 180_000, 29_000, false)]
    [InlineData("Ranged", 25_000, 29_000, false)]
    [InlineData("Ranged", 25_000, 12_000, true)]
    public void TheSuccubusIsKilledByEveryoneButTanksWhileTheBossHasMoreHpLeft(string role, uint boss, uint succubus, bool kill)
        => Assert.Equal(kill, SuccubusRule.Kill(role, boss, succubus));
}
