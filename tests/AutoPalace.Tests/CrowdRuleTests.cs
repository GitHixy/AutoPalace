using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class CrowdRuleTests
{
    [Theory]
    [InlineData(57, 51, 3, false, true)]
    [InlineData(57, 51, 2, false, false)] // a pack
    [InlineData(50, 51, 6, false, false)]
    [InlineData(57, 51, 6, true, false)]  // its regen carries a crowd
    [InlineData(150, int.MaxValue, 6, false, false)]
    public void A_crowd_is_more_than_a_pack(int floor, int from, int others, bool anointed, bool crowd)
        => Assert.Equal(crowd, CrowdRule.TooMany(floor, from, others, anointed));
}
