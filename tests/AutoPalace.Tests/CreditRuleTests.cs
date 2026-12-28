using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class CreditRuleTests
{
    [Theory]
    [InlineData(4, false)] // one kill hardly ever opens it from there
    [InlineData(5, true)]
    public void Only_with_the_way_out_near_enough(int progress, bool waits)
        => Assert.Equal(waits, CreditRule.Wait(1, 0, false, 4, Runner.CairnQuotaMin, progress));

    [Theory]
    [InlineData(1.0, 0, false, 4, true)]
    [InlineData(1.0, 1, false, 4, false)] // another one on us
    [InlineData(1.0, 0, true, 4, false)] // open already
    [InlineData(1.0, 0, false, 0, false)] // the first kill never opens it
    [InlineData(4.0, 0, false, 4, false)] // something else is wrong: go on
    public void Waits_only_for_a_kill_that_may_open_the_way_out(double since, int others, bool open, int kills, bool waits)
        => Assert.Equal(waits, CreditRule.Wait(since, others, open, kills, Runner.CairnQuotaMin, 6));
}
