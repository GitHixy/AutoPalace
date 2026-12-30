using AutoPalace.Engine;
using AutoPalace.Game;
using AutoPalace.Learning;
using AutoPalace.Models;
using Xunit;

namespace AutoPalace.Tests;

/// <summary>
/// The pomander rules as they stand: each test is one situation and the pomander (or none) it should give.
/// A failing test means a rule changed: on purpose, update the test; by accident, fix the rule.
/// </summary>
public class PomanderPolicyTests
{
    private static readonly Arm Steady = new("steady", "Level: level up, then the Cairn", ClearMode.Leveling, 0, 1);
    private static readonly Arm Careful = new("careful", "Direct: only what opens the Cairn", ClearMode.Passage, 0, 0);

    /// <summary>A title run on <paramref name="floor"/>, out of combat at full HP, the floor-start routine done, nothing in the bag.</summary>
    private static PomanderContext Ctx(int floor, Arm? arm = null, RunKind kind = RunKind.Title, double emergencyHp = 0.45)
    {
        var a = arm ?? Steady;
        return new PomanderContext
        {
            Palace = new PalaceSnapshot { InPalace = true, Floor = floor },
            Config = new Configuration(),
            Kind = kind,
            Plan = new FloorPlan(a, a.Clear, a.MaxPull, true, false, false, emergencyHp, "test"),
            HpRatio = 1f,
            FloorStartDone = true,
            BossBuffsDone = true,
            DangerBuffsDone = true,
        };
    }

    private static PomanderContext With(PomanderContext c, params (Pomander P, int N)[] bag)
    {
        foreach (var (p, n) in bag) c.Palace.Pomanders[(int)p] = n;
        return c;
    }

    private static Pomander? Pick(PomanderContext c) => PomanderPolicy.Decide(c)?.Pomander;

    [Theory]
    [InlineData(3, 2, false, true)]
    [InlineData(2, 2, false, false)] // kept for three
    [InlineData(3, 1, false, false)]
    [InlineData(3, 2, true, false)]  // a pack the tank took
    public void One_of_three_witchings_goes_on_two_monsters(int count, int aggro, bool packs, bool used)
    {
        var c = With(Ctx(35), (Pomander.Witching, count));
        c.InCombat = true;
        c.Aggro = aggro;
        c.TankPacks = packs;
        Assert.Equal(used ? Pomander.Witching : null, Pick(c));
    }

    [Theory]
    [InlineData(45, 3, 0, 3, false, true)]
    [InlineData(145, 3, 0, 3, false, true)]
    [InlineData(45, 2, 0, 3, false, false)]
    [InlineData(15, 3, 0, 3, false, false)]  // too easy for one
    [InlineData(45, 3, 8, 3, false, false)]  // the Cairn is nearly open
    [InlineData(45, 3, 0, 2, false, false)]  // too few monsters around
    [InlineData(45, 3, 0, 3, true, false)]   // a pack the tank took
    public void One_of_three_rages_goes_on_the_kills(int floor, int count, int progress, int near, bool packs, bool used)
    {
        var c = With(Ctx(floor), (Pomander.Rage, count));
        c.InCombat = true;
        c.Aggro = 1;
        c.MonstersNear = near;
        c.TankPacks = packs;
        c.Palace.PassageProgress = progress;
        Assert.Equal(used ? Pomander.Rage : null, Pick(c));
    }

    [Theory]
    [InlineData(38, 400, 0, Pomander.Strength)]
    [InlineData(38, 480, 0, null)]      // the boss may still need it
    [InlineData(38, 400, 300, null)]    // one is running already
    [InlineData(40, 400, 0, null)]      // the boss floor has its own rule
    public void The_last_strength_goes_when_it_covers_the_rest_of_the_set(int floor, int setLeft, int running, Pomander? expected)
    {
        var c = With(Ctx(floor), (Pomander.Strength, 1));
        c.SetLeft = setLeft;
        c.StrengthLeft = running;
        Assert.Equal(expected, Pick(c));
    }

    [Theory]
    [InlineData(45, 2, false, null)]
    [InlineData(45, 2, true, Pomander.Flight)]
    [InlineData(45, 3, false, Pomander.Flight)]
    [InlineData(105, 1, false, Pomander.Flight)]
    public void Two_flights_wait_for_the_deep_floors(int floor, int held, bool late, Pomander? expected)
    {
        var c = With(Ctx(floor), (Pomander.Flight, held));
        c.FloorStartDone = false;
        c.SetLate = late;
        Assert.Equal(expected, Pick(c));
    }

    // ------------------------------------------------------------ nothing to do

    [Fact]
    public void EmptyBagGivesNothing() => Assert.Null(Pick(Ctx(15)));

    [Fact]
    public void OffInSettingsGivesNothing()
    {
        var c = With(Ctx(15), (Pomander.Witching, 3));
        c.Config.AutoPomanders = false;
        c.InCombat = true;
        c.Aggro = 5;
        Assert.Null(Pick(c));
    }

    [Fact]
    public void TransformedGivesNothing()
    {
        var c = With(Ctx(15), (Pomander.Witching, 3));
        c.Transfigured = true;
        c.InCombat = true;
        c.Aggro = 5;
        Assert.Null(Pick(c));
    }

    // ------------------------------------------------------------ Item Penalty

    [Fact]
    public void ItemPenaltyOnlySerenityPast30()
    {
        var c = With(Ctx(45), (Pomander.Serenity, 1), (Pomander.Witching, 3));
        c.ItemPenalty = true;
        Assert.Equal(Pomander.Serenity, Pick(c));
        c.Palace.PassageProgress = 11;
        Assert.Null(Pick(c));
    }

    [Fact]
    public void ItemPenaltyBelow31GivesNothing()
    {
        var c = With(Ctx(25), (Pomander.Serenity, 1));
        c.ItemPenalty = true;
        Assert.Null(Pick(c));
    }

    // ------------------------------------------------------------ Witching

    [Fact]
    public void WitchingOnThreeEnemies()
    {
        var c = With(Ctx(15), (Pomander.Witching, 1));
        c.InCombat = true;
        c.Aggro = 3;
        Assert.Equal(Pomander.Witching, Pick(c));
    }

    [Fact]
    public void NoWitchingOnBossFloor()
    {
        var c = With(Ctx(30), (Pomander.Witching, 1));
        c.InCombat = true;
        c.Aggro = 3;
        Assert.Null(Pick(c));
    }

    [Fact]
    public void TankPacksHoldThreeAtFullHp()
    {
        var c = With(Ctx(15), (Pomander.Witching, 1));
        c.InCombat = true;
        c.TankPacks = true;
        c.Aggro = 3;
        Assert.Null(Pick(c));
    }

    [Theory]
    [InlineData(5, 1.0f)]
    [InlineData(4, 0.45f)]
    [InlineData(3, 0.35f)]
    public void TankPacksWitchWhenItGetsBad(int aggro, float hp)
    {
        var c = With(Ctx(15, emergencyHp: 0.2), (Pomander.Witching, 1));
        c.InCombat = true;
        c.TankPacks = true;
        c.Aggro = aggro;
        c.HpRatio = hp;
        Assert.Equal(Pomander.Witching, Pick(c));
    }

    [Fact]
    public void SecondWitchingOnlyForAFreshPack()
    {
        var c = With(Ctx(15), (Pomander.Witching, 2));
        c.InCombat = true;
        c.Aggro = 3;
        c.UsedThisFloor.Add(Pomander.Witching);
        c.SinceWitching = TimeSpan.FromSeconds(10);
        c.FreshAggro = 3;
        Assert.Null(Pick(c));

        c.SinceWitching = TimeSpan.FromSeconds(30);
        Assert.Equal(Pomander.Witching, Pick(c));

        c.FreshAggro = 1;
        Assert.Null(Pick(c));
    }

    // ------------------------------------------------------------ Rage

    [Fact]
    public void RagePast100WhenWitchingIsGone()
    {
        var c = With(Ctx(125), (Pomander.Rage, 2));
        c.InCombat = true;
        c.Aggro = 3;
        Assert.Equal(Pomander.Rage, Pick(c));
    }

    [Theory]
    [InlineData(true, null)]
    [InlineData(false, Pomander.Rage)]
    public void NoRageOnAWitchedPack(bool witched, Pomander? expected)
    {
        var c = With(Ctx(125), (Pomander.Rage, 1));
        c.InCombat = true;
        c.Aggro = 2;
        c.HpRatio = 0.36f;
        c.UsedThisFloor.Add(Pomander.Witching);
        c.SinceWitching = TimeSpan.FromSeconds(4);
        c.AllWitched = witched;
        Assert.Equal(expected, Pick(c));
    }

    [Theory]
    [InlineData(3, 3, 0.9f, null)]          // the Witching caught them all
    [InlineData(4, 3, 0.9f, null)]          // one more came: nothing to spend a Rage on
    [InlineData(3, 1, 0.9f, null)]
    [InlineData(3, 1, 0.7f, Pomander.Rage)] // two still hit and HP is going
    [InlineData(6, 3, 0.9f, Pomander.Rage)]
    [InlineData(3, 0, 0.9f, Pomander.Rage)] // it wore off, or missed
    public void After_a_witching_only_those_it_missed_call_for_a_rage(int onUs, int witched, float hp, Pomander? expected)
    {
        var c = With(Ctx(148), (Pomander.Rage, 2));
        c.InCombat = true;
        c.Aggro = onUs;
        c.Witched = witched;
        c.AllWitched = onUs == witched;
        c.HpRatio = hp;
        c.UsedThisFloor.Add(Pomander.Witching);
        c.SinceWitching = TimeSpan.FromSeconds(3);
        Assert.Equal(expected, Pick(c));
    }

    [Fact]
    public void RageKeptWhenOnlyOneBefore181()
    {
        var c = With(Ctx(125), (Pomander.Rage, 1));
        c.InCombat = true;
        c.Aggro = 3;
        Assert.Null(Pick(c));
    }

    [Theory]
    [InlineData(5, 0.7f, false, Pomander.Rage)]
    [InlineData(8, 0.7f, true, Pomander.Rage)] // a tank taking packs never chose eight
    [InlineData(5, 0.9f, true, null)]          // not needed yet
    [InlineData(4, 0.7f, true, null)]
    public void The_last_Rage_goes_on_a_crowd(int aggro, float hp, bool packs, Pomander? expected)
    {
        var c = With(Ctx(148), (Pomander.Rage, 1));
        c.InCombat = true;
        c.Aggro = aggro;
        c.HpRatio = hp;
        c.TankPacks = packs;
        Assert.Equal(expected, Pick(c));
    }

    [Fact]
    public void NoRageWithKnockbackPenalty()
    {
        var c = With(Ctx(125), (Pomander.Rage, 3));
        c.InCombat = true;
        c.Aggro = 3;
        c.KnockbackPenalty = true;
        Assert.Null(Pick(c));
    }

    [Fact]
    public void RageForTheClockUnder100KeepsOne()
    {
        var c = With(Ctx(55), (Pomander.Rage, 2));
        c.InCombat = true;
        c.Aggro = 1;
        c.RageForTime = true;
        Assert.Equal(Pomander.Rage, Pick(c));

        c.Palace.Pomanders[(int)Pomander.Rage] = 1;
        Assert.Null(Pick(c));
    }

    [Fact]
    public void NoRageForTheClockOnceTheCairnIsOpen()
    {
        var c = With(Ctx(55), (Pomander.Rage, 3));
        c.InCombat = true;
        c.Aggro = 1;
        c.RageForTime = true;
        c.Palace.PassageProgress = 11;
        Assert.Null(Pick(c));
    }

    [Fact]
    public void NoRageForTheClockWhenHurt()
    {
        var c = With(Ctx(55), (Pomander.Rage, 3));
        c.InCombat = true;
        c.Aggro = 1;
        c.RageForTime = true;
        c.HpRatio = 0.55f;
        Assert.Null(Pick(c));
    }

    // ------------------------------------------------------------ emergencies

    [Fact]
    public void RaisingFirstInAnEmergency()
    {
        var c = With(Ctx(35), (Pomander.Raising, 1), (Pomander.Steel, 3));
        c.InCombat = true;
        c.Aggro = 1;
        c.HpRatio = 0.3f;
        Assert.Equal(Pomander.Raising, Pick(c));
    }

    [Fact]
    public void SteelInAnEmergencyWhenNotUp()
    {
        var c = With(Ctx(35), (Pomander.Steel, 2));
        c.InCombat = true;
        c.Aggro = 1;
        c.HpRatio = 0.3f;
        Assert.Equal(Pomander.Steel, Pick(c));

        c.SteelLeft = 200;
        Assert.Null(Pick(c));
    }

    [Fact]
    public void LastSteelKeptForTheBossLateInTheSetAboveHalf()
    {
        // Floor 37, title run: the last Steel waits for the boss unless HP is under half.
        var c = With(Ctx(37, emergencyHp: 0.6), (Pomander.Steel, 1));
        c.InCombat = true;
        c.Aggro = 1;
        c.HpRatio = 0.55f;
        Assert.Null(Pick(c));

        c.HpRatio = 0.45f;
        Assert.Equal(Pomander.Steel, Pick(c));
    }

    [Theory]
    [InlineData(157, true, 0.4f, false)]
    [InlineData(152, true, 0.4f, false)]
    [InlineData(152, true, 0.2f, true)]
    [InlineData(152, false, 0.4f, true)]
    [InlineData(125, true, 0.4f, true)]
    public void A_damage_dealers_last_Steel_is_the_deep_bosss(int floor, bool dps, float hp, bool used)
    {
        var c = With(Ctx(floor), (Pomander.Steel, 1));
        c.InCombat = true;
        c.Aggro = 1;
        c.Dps = dps;
        c.HpRatio = hp;
        Assert.Equal(used ? Pomander.Steel : null, Pick(c));

        c = With(c, (Pomander.Steel, 2));
        Assert.Equal(Pomander.Steel, Pick(c));
    }

    // ------------------------------------------------------------ cures

    [Fact]
    public void PurityForPox()
    {
        var c = With(Ctx(35), (Pomander.Purity, 1));
        c.Pox = true;
        Assert.Equal(Pomander.Purity, Pick(c));
    }

    [Fact]
    public void SerenityForAmnesiaEvenTheLastOne()
    {
        var c = With(Ctx(35), (Pomander.Serenity, 1));
        c.Amnesia = true;
        Assert.Equal(Pomander.Serenity, Pick(c));
    }

    [Fact]
    public void LastSerenityKeptAgainstABadEnchantment()
    {
        var c = With(Ctx(35), (Pomander.Serenity, 1));
        c.BadEnchantment = true;
        Assert.Null(Pick(c));

        c.Palace.Pomanders[(int)Pomander.Serenity] = 2;
        Assert.Equal(Pomander.Serenity, Pick(c));
    }

    [Fact]
    public void GloomCountsOnlyPast170()
    {
        var c = With(Ctx(165), (Pomander.Serenity, 2));
        c.Gloom = true;
        Assert.Null(Pick(c));

        c.Palace.Floor = 175;
        Assert.Equal(Pomander.Serenity, Pick(c));
    }

    // ------------------------------------------------------------ 91-99 and Resolution

    [Fact]
    public void ResolutionOn91To99KeepsThreeForNybeth()
    {
        var c = With(Ctx(95), (Pomander.Resolution, 4));
        c.InCombat = true;
        c.Aggro = 2;
        Assert.Equal(Pomander.Resolution, Pick(c));

        c.Palace.Pomanders[(int)Pomander.Resolution] = 2;
        Assert.Null(Pick(c));
    }

    [Fact]
    public void ResolutionOn91To99KeepsThreeEvenWhenHurting()
    {
        var c = With(Ctx(97), (Pomander.Resolution, 3));
        c.InCombat = true;
        c.Aggro = 3;
        c.HpRatio = 0.4f;
        Assert.Null(Pick(c));

        c.Palace.Pomanders[(int)Pomander.Resolution] = 4;
        Assert.Equal(Pomander.Resolution, Pick(c));
    }

    // ------------------------------------------------------------ out of combat

    [Fact]
    public void RaisingSwitchOffKeepsItForLowHp()
    {
        var c = With(Ctx(15), (Pomander.Raising, 1));
        c.Config.PomanderRaisingOnBoss = false;
        Assert.NotEqual(Pomander.Raising, Pick(c));

        c.InCombat = true;
        c.Aggro = 1;
        c.HpRatio = 0.2f;
        Assert.Equal(Pomander.Raising, Pick(c));
    }

    [Fact]
    public void RaisingArmedAsSoonAsWeHaveOne()
    {
        var c = With(Ctx(15), (Pomander.Raising, 1));
        Assert.Equal(Pomander.Raising, Pick(c));

        c.RaisingArmed = true;
        Assert.Null(Pick(c));
    }

    [Fact]
    public void BossBuffsBeforeThePull()
    {
        var c = With(Ctx(100), (Pomander.Steel, 1), (Pomander.Strength, 1));
        c.BossBuffsDone = false;
        Assert.Equal(Pomander.Steel, Pick(c));

        c.UsedThisFloor.Add(Pomander.Steel);
        Assert.Equal(Pomander.Strength, Pick(c));
    }

    [Theory]
    [InlineData(10, 1, false)] // kept for the boss on 20
    [InlineData(10, 2, true)]
    [InlineData(20, 1, true)]
    [InlineData(50, 1, false)]
    public void TheOnlySteelIsForTheBossOn20(int floor, int count, bool used)
    {
        var c = With(Ctx(floor), (Pomander.Steel, count));
        c.BossBuffsDone = false;
        Assert.Equal(used ? Pomander.Steel : null, Pick(c));
    }

    [Fact]
    public void NoBossSteelWhileTheLastOneLasts()
    {
        var c = With(Ctx(100), (Pomander.Steel, 2));
        c.BossBuffsDone = false;
        c.SteelLeft = 300;
        Assert.Null(Pick(c));
    }

    [Fact]
    public void IntuitionWhenTheHoardIsSensed()
    {
        var c = With(Ctx(35), (Pomander.Intuition, 1));
        c.HoardSensed = true;
        Assert.Equal(Pomander.Intuition, Pick(c));
    }

    [Fact]
    public void SafetyAtFloorStartFrom51WithASpare()
    {
        var c = With(Ctx(55), (Pomander.Safety, 2));
        c.FloorStartDone = false;
        Assert.Equal(Pomander.Safety, Pick(c));

        c.Palace.Pomanders[(int)Pomander.Safety] = 1;
        Assert.Null(Pick(c));
    }

    [Fact]
    public void DeepFloorsSpendTheLastSafety()
    {
        var c = With(Ctx(115), (Pomander.Safety, 1));
        c.FloorStartDone = false;
        Assert.Null(Pick(c));

        c.Palace.Pomanders[(int)Pomander.Safety] = 2;
        Assert.Equal(Pomander.Safety, Pick(c));
    }

    [Fact]
    public void NoAffluenceOnTheLastFloorOfASet()
    {
        var c = With(Ctx(39, Careful), (Pomander.Affluence, 1));
        c.FloorStartDone = false;
        Assert.Null(Pick(c));

        c.Palace.Floor = 38;
        Assert.Equal(Pomander.Affluence, Pick(c));
    }

    [Theory]
    [InlineData(19, 3, false)] // a boss next
    [InlineData(18, 3, false)] // too early to be worth it
    [InlineData(20, 3, false)] // the boss floor itself
    [InlineData(21, 3, true)]
    [InlineData(35, 3, true)]
    [InlineData(35, 2, false)] // kept until one is spare
    [InlineData(97, 3, true)]
    [InlineData(98, 3, false)]
    [InlineData(135, 3, false)] // a room of mimics is too much
    public void A_spare_alteration_changes_a_room_of_the_next_floor(int floor, int count, bool used)
    {
        var c = With(Ctx(floor), (Pomander.Alteration, count));
        c.FloorStartDone = false;
        Assert.Equal(used, Pick(c) == Pomander.Alteration);
    }

    [Fact]
    public void Never_an_alteration_with_a_flight_or_late_or_twice()
    {
        (int, int) floors = (21, 98);
        Assert.True(AlterRule.Worth(35, 3, floors, false, new HashSet<Pomander>()));
        Assert.True(AlterRule.HitFrom(melee: true) < 3f); // it never wakes: we have to be in reach of it
        Assert.False(AlterRule.Worth(35, 3, floors, true, new HashSet<Pomander>()));
        foreach (var other in new[] { Pomander.Flight, Pomander.Devotion, Pomander.Alteration })
            Assert.False(AlterRule.Worth(35, 3, floors, false, new HashSet<Pomander> { other }));
        Assert.False(AlterRule.Worth(35, 3, (0, 0), false, new HashSet<Pomander>())); // a dungeon without the rule
    }

    [Fact]
    public void Fortune_first_on_a_floor_with_a_changed_room()
    {
        var c = With(Ctx(35, Careful), (Pomander.Affluence, 1), (Pomander.Fortune, 1));
        c.FloorStartDone = false;
        c.Altered = true;
        Assert.Equal(Pomander.Fortune, Pick(c));
    }

    [Fact]
    public void FortuneFirstOnAFloorOfKills()
    {
        var c = With(Ctx(35, Steady), (Pomander.Affluence, 1), (Pomander.Fortune, 1));
        c.FloorStartDone = false;
        Assert.Equal(Pomander.Fortune, Pick(c));

        var direct = With(Ctx(35, Careful), (Pomander.Affluence, 1), (Pomander.Fortune, 1));
        direct.FloorStartDone = false;
        Assert.Equal(Pomander.Affluence, Pick(direct));
    }
}
