using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class StoneSwapRuleTests
{
    [Theory]
    [InlineData(0, true, true, false, false, 0, true)]
    [InlineData(1, true, true, false, false, 0, false)] // there's room: nothing to make
    [InlineData(0, false, true, false, false, 0, false)]
    [InlineData(0, true, false, false, false, 0, false)]
    [InlineData(0, true, true, true, false, 0, false)]  // one a floor
    [InlineData(0, true, true, false, true, 11, false)]
    [InlineData(0, true, true, false, false, 7, false)]
    public void Silver_with_three_held(int free, bool spare, bool title, bool spent, bool open, int progress, bool worth)
        => Assert.Equal(worth, StoneSwapRule.Can(free, spare, title, spent, open, progress));
}
