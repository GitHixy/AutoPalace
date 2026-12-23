using System.Linq;
using AutoPalace.Dungeons;
using Xunit;

namespace AutoPalace.Tests;

public class FamilyTests
{
    [Fact]
    public void ThisPluginIsInTheFamilyAndReleased()
    {
        var profile = new PalaceProfile();
        var me = Assert.Single(Family.All, p => p.Name == profile.PluginName);
        Assert.True(me.Released);
        Assert.Equal(profile.SiteApi, me.Slug);
        Assert.Equal(profile.Name, me.Dungeon);
    }

    [Fact]
    public void SlugsAreUnique() => Assert.Equal(Family.All.Count, Family.All.Select(p => p.Slug).Distinct().Count());
}
