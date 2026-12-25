using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

/// <summary>How the brain scores a floor, keeps its stats, tunes the emergency HP and picks a play style.</summary>
public class BrainTests : IDisposable
{
    private readonly string dir = Directory.CreateTempSubdirectory("autopalace-tests-").FullName;
    private readonly Brain brain;

    public BrainTests() => brain = new Brain(dir);

    public void Dispose()
    {
        try { Directory.Delete(dir, true); } catch { /* a file still open: leave it */ }
    }

    private static FloorRecord Floor(int floor, string arm = "steady", double seconds = 120, float minHp = 0.9f,
                                     bool died = false, bool timedOut = false, int stuck = 0)
        => new() { Floor = floor, Role = "Tank", Arm = arm, Seconds = seconds, MinHp = minHp, Died = died, TimedOut = timedOut, StuckEvents = stuck };

    private static readonly Dictionary<uint, (string Name, float MinHp)> Nobody = [];

    // ------------------------------------------------------------ the score of a floor

    [Fact]
    public void DeathScoresMinusOne() => Assert.Equal(-1, Brain.Reward(Floor(15, died: true)));

    [Fact]
    public void TimeoutScoresMinusPointFour() => Assert.Equal(-0.4, Brain.Reward(Floor(15, timedOut: true)));

    [Fact]
    public void PerfectFastFloorScoresOne() => Assert.Equal(1, Brain.Reward(Floor(15, seconds: 0, minHp: 1f)), 6);

    [Fact]
    public void RiskSlownessAndStuckEachCost()
    {
        // 1 - 0.6 * 0.5 (half HP lost) - 0.3 * 0.5 (150 of 300 s) - 0.05 * 2 (stuck twice)
        Assert.Equal(0.45, Brain.Reward(Floor(15, seconds: 150, minHp: 0.5f, stuck: 2)), 6);
    }

    [Fact]
    public void SlownessCapsAtFiveMinutes()
        => Assert.Equal(Brain.Reward(Floor(15, seconds: 300)), Brain.Reward(Floor(15, seconds: 3000)), 6);

    // ------------------------------------------------------------ the stats

    [Fact]
    public void ArmStatsDecayOlderFloors()
    {
        var s = new ArmStats();
        s.Add(1, 100, 0.8, false);
        s.Add(0, 100, 0.8, false);
        Assert.Equal(1.99, s.N, 6);
        Assert.Equal(0.99 / 1.99, s.Mean, 6);
    }

    [Fact]
    public void HitExpectIsTheWorstUntilThreeThenCapped()
    {
        var h = new HitStats();
        h.Add(0.2);
        h.Add(0.6);
        Assert.Equal(0.6, h.Expect, 6);
        h.Add(0.1);
        // Mean 0.3, times 1.3 = 0.39, under the worst (0.6).
        Assert.Equal(0.39, h.Expect, 6);
    }

    [Fact]
    public void MobDangerousAfterADeathOrTwoCloseCalls()
    {
        Assert.True(new MobStats { Encounters = 1, Deaths = 1, SumMinHp = 0 }.IsDangerous);
        Assert.False(new MobStats { Encounters = 1, SumMinHp = 0.1 }.IsDangerous);
        Assert.True(new MobStats { Encounters = 2, SumMinHp = 0.6 }.IsDangerous);
    }

    [Fact]
    public void OneDeathInManyMeetingsDoesNotBreakPacks()
    {
        Assert.False(new MobStats { Encounters = 66, Deaths = 1, SumMinHp = 63 }.BreaksPacks);
        Assert.True(new MobStats { Encounters = 10, Deaths = 1, SumMinHp = 8 }.BreaksPacks);
    }

    // ------------------------------------------------------------ emergency HP

    [Fact]
    public void EmergencyHpStartsLowerBefore101()
    {
        Assert.Equal(0.35, brain.Tuning(5).EmergencyHp, 6);
        Assert.Equal(0.45, brain.Tuning(12).EmergencyHp, 6);
    }

    [Fact]
    public void DeathRaisesEmergencyHp()
    {
        brain.Learn(Floor(15, died: true), Nobody);
        Assert.Equal(0.43, brain.Tuning(1).EmergencyHp, 6);
    }

    [Fact]
    public void CloseCallRaisesItALittle()
    {
        brain.Learn(Floor(15, minHp: 0.1f), Nobody);
        Assert.Equal(0.38, brain.Tuning(1).EmergencyHp, 6);
    }

    [Fact]
    public void TenCleanFloorsLowerIt()
    {
        for (var i = 0; i < 9; i++) brain.Learn(Floor(15), Nobody);
        Assert.Equal(0.35, brain.Tuning(1).EmergencyHp, 6);
        brain.Learn(Floor(15), Nobody);
        Assert.Equal(0.34, brain.Tuning(1).EmergencyHp, 6);
    }

    [Fact]
    public void EmergencyHpNeverPast65()
    {
        for (var i = 0; i < 10; i++) brain.Learn(Floor(15, died: true), Nobody);
        Assert.Equal(0.65, brain.Tuning(1).EmergencyHp, 6);
    }

    [Fact]
    public void KillerIsRemembered()
    {
        var engaged = new Dictionary<uint, (string Name, float MinHp)> { [42] = ("Palace Slime", 0f) };
        var r = Floor(15, died: true);
        r.KilledBy = "Palace Slime";
        brain.Learn(r, engaged);
        Assert.True(brain.Mob(42)!.IsDangerous);
        Assert.Equal(1, brain.Mob(42)!.Deaths);
    }

    [Fact]
    public void TimeoutBlamesNoMonster()
    {
        var engaged = new Dictionary<uint, (string Name, float MinHp)> { [7] = ("Palace Sprite", 0.1f) };
        brain.Learn(Floor(1, timedOut: true), engaged);
        Assert.Null(brain.Mob(7));
    }

    // ------------------------------------------------------------ picking a play style

    [Fact]
    public void TitleRunStartsWithTheDefault()
    {
        Assert.Equal("steady", brain.Choose("Tank", 3, explore: false).Id);
        Assert.Equal("careful", brain.Choose("Tank", 12, explore: false).Id);
    }

    [Fact]
    public void TitleRunNeverPicksAStyleThatKilledUs()
    {
        // "hunter" scores best but died once: the title run keeps to the default.
        for (var i = 0; i < 5; i++) brain.Learn(Floor(35, arm: "hunter", seconds: 60, minHp: 0.95f), Nobody);
        brain.Learn(Floor(35, arm: "hunter", died: true), Nobody);
        Assert.Equal("steady", brain.Choose("Tank", 3, explore: false).Id);
    }

    [Fact]
    public void TitleRunTakesAProvenBetterStyle()
    {
        for (var i = 0; i < 6; i++)
        {
            brain.Learn(Floor(35, arm: "hunter", seconds: 60, minHp: 0.95f), Nobody);
            brain.Learn(Floor(35, arm: "steady", seconds: 280, minHp: 0.5f), Nobody);
        }
        Assert.Equal("hunter", brain.Choose("Tank", 3, explore: false).Id);
    }

    [Fact]
    public void GuardedChoiceNeverTakesTheRiskiestStyle()
    {
        for (var i = 0; i < 200; i++)
            Assert.NotEqual("pull3", brain.ChooseGuarded("Tank", 3).Id);
    }

    [Fact]
    public void ADeadlyCastStaysDeadlyHoweverOftenItsDodged()
    {
        brain.LearnHit("the Ram's Voice", 0.86f);
        for (var i = 0; i < 8; i++) brain.LearnHit("the Ram's Voice", 0f);
        Assert.True(brain.ExpectedHit("the Ram's Voice") < 0.5);
        Assert.Equal(0.86, brain.WorstHit("the Ram's Voice"), 2);
        Assert.False(brain.NeverHurt("the Ram's Voice"));
    }

    [Fact]
    public void ACastNeverHurtOnlyAfterFiveMeasures()
    {
        for (var i = 0; i < 4; i++) brain.LearnHit("Entangle", 0f);
        Assert.False(brain.NeverHurt("Entangle"));
        brain.LearnHit("Entangle", 0f);
        Assert.True(brain.NeverHurt("Entangle"));
        Assert.False(brain.NeverHurt("Never seen"));
    }
}
