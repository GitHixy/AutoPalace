using AutoPalace.Engine;
using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

public class ThreatRuleTests
{
    [Fact]
    public void The_one_that_hits_hardest_for_its_hp_comes_first()
    {
        var (soft, hard) = (ThreatRule.Worth(140, 100_000), ThreatRule.Worth(330, 100_000));
        Assert.Equal(ThreatRule.Most, ThreatRule.Score(hard, hard));
        Assert.True(ThreatRule.Score(soft, hard) < 20f);
    }

    [Fact]
    public void One_nearly_dead_passes_a_harder_one()
        => Assert.True(ThreatRule.Worth(140, 20_000) > ThreatRule.Worth(330, 100_000));

    [Theory]
    [InlineData(100f, 120f, false)] // no clear difference: the one already chosen
    [InlineData(100f, 200f, true)]
    public void The_neighbour_is_pulled_instead_when_it_hits_much_harder(float picked, float other, bool instead)
        => Assert.Equal(instead, ThreatRule.PullInstead(picked, other));

    [Theory]
    [InlineData("AutoPalace")]
    [InlineData("AutoHeaven")]
    [InlineData("AutoOrthos")]
    [InlineData("AutoPilgrim")]
    public void Every_dungeon_has_its_figures(string plugin) => Assert.True(MonsterThreat.Of(plugin, 0) > 10f);

    [Fact]
    public void A_mammoth_hits_harder_than_the_average_and_an_unknown_one_counts_as_average()
    {
        Assert.True(MonsterThreat.Of("AutoHeaven", 7357) > MonsterThreat.Of("AutoHeaven", 0));
        Assert.Equal(MonsterThreat.Of("AutoHeaven", 0), MonsterThreat.Of("AutoHeaven", 999_999));
    }
}
