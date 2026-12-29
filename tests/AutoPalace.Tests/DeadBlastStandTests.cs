using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class DeadBlastStandTests
{
    [Theory]
    [InlineData(true, true, true)]
    [InlineData(true, false, true)]
    [InlineData(false, false, true)]
    [InlineData(false, true, false)]
    public void StaysOutUntilItHasBlownUp(bool ran, bool inCombat, bool stands)
        => Assert.Equal(stands, DeadBlastRule.Stands(ran, inCombat));
}
