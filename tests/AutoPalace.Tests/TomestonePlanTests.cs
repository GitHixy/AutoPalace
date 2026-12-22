using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class TomestonePlanTests
{
    [Fact]
    public void OnlyTheOnesAtTheirLine()
    {
        var over = TomestonePlan.OverTheLine([("Poetics", 1500, 1500), ("Mathematics", 1499, 1500), ("Mnemonics", 2000, 1800)]);
        Assert.Equal(["Poetics", "Mnemonics"], over);
    }

    [Fact]
    public void ALineOfZeroNeverShops()
    {
        Assert.Empty(TomestonePlan.OverTheLine([("Poetics", 2000, 0)]));
    }

    [Fact]
    public void NothingHeldNothingToDo()
    {
        Assert.Empty(TomestonePlan.OverTheLine([("Poetics", 0, 1500), ("Mathematics", 0, 1500), ("Mnemonics", 0, 1500)]));
    }
}
