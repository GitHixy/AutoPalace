using AutoPalace.Dungeons;
using AutoPalace.Game;
using Xunit;

namespace AutoPalace.Tests;

public class DungeonProfileTests
{
    private static readonly IDungeonProfile Palace = new PalaceProfile();

    [Theory]
    [InlineData(10, true)]
    [InlineData(200, true)]
    [InlineData(99, false)]
    [InlineData(1, false)]
    [InlineData(0, false)]
    public void PalaceBossFloorsAreEveryTenth(int floor, bool boss)
        => Assert.Equal(boss, Palace.IsBossFloor(floor));

    [Theory]
    [InlineData(1, 0)]
    [InlineData(10, 0)]
    [InlineData(11, 1)]
    [InlineData(200, 19)]
    [InlineData(0, 0)]
    public void PalaceBracketsAreSetsOfTen(int floor, int bracket)
        => Assert.Equal(bracket, Palace.Bracket(floor));

    [Fact]
    public void EveryBossFloorHasItsBoss()
    {
        Assert.Equal(20, Palace.Bosses.Length);
        foreach (var (floor, _) in Palace.Bosses) Assert.True(Palace.IsBossFloor(floor));
    }

    [Fact]
    public void PalaceItemRowsAreThePomanders()
    {
        Assert.Equal(Pomander.Safety, Palace.ItemOfRow(1));
        Assert.Equal(Pomander.Resolution, Palace.ItemOfRow(16));
        Assert.Equal(Pomander.None, Palace.ItemOfRow(0));
        Assert.Equal(Pomander.None, Palace.ItemOfRow(17));
        Assert.Equal(16, Palace.Items.Length);
        Assert.Equal("Pomander of Sight", Palace.ItemName(Pomander.Sight));
    }

    // The site's tables, the custom repo entry and the VBM preset are found by these: changing them loses data.
    [Fact]
    public void PalaceIdentityStaysAsPublished()
    {
        Assert.Equal("AutoPalace", Palace.PluginName);
        Assert.Equal("autopalace", Palace.SiteApi);
        Assert.Equal(1u, Palace.DeepDungeonId);
        Assert.Equal(51, Palace.ShortcutFloor);
    }
}
