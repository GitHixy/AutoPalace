using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class BlastClockTests
{
    private static readonly TimedBlast Mist = new(8958, 12413, 9.7f, 13.7f, 7.5f, 560);

    /// <summary>Times from a recorded fight: Bloody Caress at 1.9, 15.6 and 28.9 s, Acid Mist at 13.6 and 15.4.</summary>
    [Fact]
    public void AwayBeforeTheBlastOnly()
    {
        var c = new BlastClock(Mist);
        Assert.False(c.Due(1));
        c.Marked(1.9, false);
        Assert.False(c.Due(8));
        Assert.True(c.Due(13.6));
        Assert.True(c.Due(15.4));
        c.Marked(15.6, true);
        Assert.False(c.Due(17));
        Assert.False(c.Due(27));   // no blast after the second marker
        c.Marked(28.9, false);
        Assert.True(c.Due(40.6));
    }

    [Fact]
    public void TheSecondMarkerStartsNoRoundWhenItComesLate()
    {
        var c = new BlastClock(Mist);
        c.Marked(0, false);
        c.Marked(16.5, false);
        Assert.False(c.Due(28));
    }

    [Fact]
    public void AFreshPoisonTellsTheSecondMarkerFromTheFirst()
    {
        var c = new BlastClock(Mist);
        c.Marked(20, true);
        Assert.False(c.Due(31));
        c.Marked(33.4, false);
        Assert.True(c.Due(45));
    }
}
