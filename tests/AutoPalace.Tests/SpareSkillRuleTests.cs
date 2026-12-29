using System.Linq;
using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class SpareSkillRuleTests
{
    private const uint Warrior = 21, Paladin = 19, Viper = 41, Bard = 23;

    private static SpareSkill Skill(uint job, string name) => SpareSkillRule.For(job).Single(s => s.Name == name);

    [Theory]
    [InlineData(Warrior, "Equilibrium", 0.5f, 1, 0.1f, true)] // a heal: also at the very end of a fight
    [InlineData(Warrior, "Equilibrium", 0.7f, 3, 3f, false)]
    [InlineData(Viper, "Second Wind", 0.45f, 1, 1f, true)]
    [InlineData(Paladin, "Bulwark", 0.95f, 2, 2f, true)]
    [InlineData(Paladin, "Bulwark", 0.95f, 1, 1f, false)]
    [InlineData(Paladin, "Bulwark", 0.7f, 1, 1f, true)]
    [InlineData(Paladin, "Bulwark", 0.7f, 1, 0.1f, false)] // dead before it hits again
    [InlineData(Paladin, "Divine Veil", 0.6f, 0, 1f, false)] // nothing near us yet
    public void Pressed_when_it_helps(uint job, string name, float hp, int onUs, float enemyHp, bool pressed)
        => Assert.Equal(pressed, Skill(job, name).Worth(hp, onUs, enemyHp));

    [Fact]
    public void Shake_It_Off_spares_the_defensives_it_would_end()
        => Assert.Equal([87u, 89u, 3832u, 735u, 2678u], Skill(Warrior, "Shake It Off").NotWith);

    [Fact]
    public void The_ranged_jobs_have_their_own_kit() => Assert.Empty(SpareSkillRule.For(Bard));
}
