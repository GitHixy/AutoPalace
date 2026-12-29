using System;
using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class SackRuleTests
{
    [Theory]
    [InlineData(1, 3, false, 0, false)]
    [InlineData(0, 3, false, 0, true)]
    [InlineData(0, 3, true, 1, false)]   // the last one's result is still to come
    [InlineData(0, 3, true, 4, true)]    // the list stays open on its own
    [InlineData(1, 3, true, 9, false)]
    [InlineData(0, -1, true, 0, true)]
    public void DoneOnceNothingIsLeftToHandOver(int held, int atStart, bool windowOpen, double emptyList, bool done)
        => Assert.Equal(done, SackRule.Finished(held, atStart, windowOpen, TimeSpan.FromSeconds(emptyList)));
}
