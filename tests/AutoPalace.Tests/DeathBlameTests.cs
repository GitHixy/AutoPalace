using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

/// <summary>Who a death is put down to.</summary>
public class DeathBlameTests
{
    private static readonly DateTime Died = new(2026, 1, 1, 12, 0, 0);

    private static EndedCast Cast(string caster, float hp, double secondsBefore, double expected = 0)
        => new(caster, "Cast", hp, expected, Died.AddSeconds(-secondsBefore));

    [Fact]
    public void TheHitTheGameReportsWins()
    {
        EndedCast[] casts = [Cast("Monk", 0.36f, 0.1, 0.36), Cast("Zaratan", 0.39f, 0.8) with { Action = "Sewer Water" }];
        Assert.Equal("Monk", DeathBlame.Blow(casts, Died)?.Caster);
        Assert.Equal("Zaratan", DeathBlame.Blow(casts, Died, "Sewer Water")?.Caster);
    }

    [Fact]
    public void TheCastThatLandedIsBlamed() => Assert.Equal("Grenade", DeathBlame.Blow([Cast("Grenade", 0.87f, 0.4)], Died)?.Caster);

    [Fact]
    public void ACastSeenGoneJustAfterTheDeathCounts() => Assert.Equal("Grenade", DeathBlame.Blow([Cast("Grenade", 0.87f, -0.1)], Died)?.Caster);

    [Fact]
    public void AnOldCastIsNot() => Assert.Null(DeathBlame.Blow([Cast("Grenade", 0.87f, 3)], Died));

    [Fact]
    public void NoCastMeansNobody() => Assert.Null(DeathBlame.Blow([], Died));

    [Fact]
    public void AtLowHpAPlainAttackIsAsLikely() => Assert.Null(DeathBlame.Blow([Cast("Bat", 0.1f, 0.4)], Died));

    [Fact]
    public void AtLowHpACastKnownToTakeItAllIsBlamed() => Assert.Equal("Bat", DeathBlame.Blow([Cast("Bat", 0.1f, 0.4, 0.2)], Died)?.Caster);

    [Fact]
    public void OfTwoCastsTheHarderHitterIsBlamed()
        => Assert.Equal("Behemoth", DeathBlame.Blow([Cast("Behemoth", 0.9f, 0.8, 0.9), Cast("Bat", 0.9f, 0.2, 0.1)], Died)?.Caster);

    [Fact]
    public void A_big_drop_goes_to_the_cast_known_to_hit_hard()
    {
        var at = new DateTime(2026, 1, 1);
        double Worst(string a) => a == "Body Slam" ? 0.47 : 0.04;
        EndedCast swinge = new("Dragon", "Swinge", 1f, 0, at);
        EndedCast slam = new("Brobinyak", "Body Slam", 1f, 0, at.AddSeconds(0.5));
        Assert.True(DeathBlame.SomeoneElses(0.39, swinge, [swinge, slam], Worst));
        Assert.False(DeathBlame.SomeoneElses(0.39, slam, [swinge, slam], Worst));
        Assert.False(DeathBlame.SomeoneElses(0.05, swinge, [swinge, slam], Worst));
        Assert.False(DeathBlame.SomeoneElses(0.39, swinge, [swinge, slam with { At = at.AddSeconds(3) }], Worst));
    }

    [Fact]
    public void A_big_drop_goes_to_the_area_we_stood_in()
    {
        var at = new DateTime(2026, 1, 1);
        double Worst(string a) => a == "Double Hex Eye" ? 0.08 : 0.05;
        EndedCast door = new("Shabti", "Death's Door", 1f, 0, at, OnUs: true);
        EndedCast gaze = new("Mirrorknight", "Double Hex Eye", 1f, 0, at.AddSeconds(0.3));
        Assert.True(DeathBlame.SomeoneElses(0.9, gaze, [door, gaze], Worst));
        Assert.False(DeathBlame.SomeoneElses(0.9, door, [door, gaze], Worst));
    }
}
