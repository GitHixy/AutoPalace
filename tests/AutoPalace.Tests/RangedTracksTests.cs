using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class RangedTracksTests
{
    private const uint Viper = 41;

    [Theory]
    [InlineData(true, false, false, false, true)]   // a Tolba on its way to us
    [InlineData(false, true, false, false, true)]   // pulled away, and waited for
    [InlineData(false, false, false, false, false)] // any other fight is VBM's as it is
    [InlineData(true, false, true, false, false)]   // walking
    [InlineData(true, false, false, true, false)]   // in reach: the real combo
    public void Only_while_standing_off(bool keptAtRange, bool waiting, bool walking, bool reach, bool shoots)
        => Assert.Equal(shoots, RangedTracks.Wanted(Viper, keptAtRange, waiting, walking, reach) != null);

    [Theory]
    [InlineData(41u, "BossMod.Autorotation.xan.VPR", "WrithingSnap")]
    [InlineData(39u, "BossMod.Autorotation.xan.RPR", "Harpe")]
    [InlineData(34u, "BossMod.Autorotation.xan.SAM", "Enpi")]
    public void The_names_VBM_knows(uint job, string module, string track)
        => Assert.Equal(new RangedTracks.Shot(module, track, "Ranged"), RangedTracks.Wanted(job, true, false, false, false));

    [Theory]
    [InlineData(21u)] // Warrior: it throws its axe on its own
    [InlineData(20u)] // Monk has nothing to throw
    public void Not_for_the_others(uint job) => Assert.Null(RangedTracks.Wanted(job, true, true, false, false));
}
