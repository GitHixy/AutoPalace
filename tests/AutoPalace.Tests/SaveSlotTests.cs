using AutoPalace.Engine;
using AutoPalace.Models;
using Xunit;

namespace AutoPalace.Tests;

public class SaveSlotTests
{
    private const uint War = 21, Mch = 31, Whm = 24;

    private static TitleRunState Run(uint job, int next) => new() { Active = true, JobId = job, NextFloor = next, Attempts = 47, BestFloor = 155 };

    private static Configuration Saved(TitleRunState title, TitleRunState? parked = null)
        => new() { TitleRun = title, ParkedRun = parked ?? new TitleRunState() };

    [Fact]
    public void AnotherJobLeavesTheSavedRunInItsSlot()
    {
        var c = Saved(Run(War, 151));
        Assert.Equal(JobSwitch.OtherSlot, Campaign.SwitchFor(c, Mch));
        Campaign.SwitchTo(c, Mch);

        var next = Campaign.Next(c)!;
        Assert.Equal((1, 1, true), (next.Slot, next.StartFloor, next.ResetFirst));
        Assert.Equal((War, 151, 0), (c.ParkedRun.JobId, c.ParkedRun.NextFloor, c.FarmSlot));
        Assert.True(c.ParkedRun.Active);
        Assert.Equal((47, 155), (c.TitleRun.Attempts, c.TitleRun.BestFloor));
    }

    [Fact]
    public void BackOnTheFirstJobItsRunGoesOn()
    {
        var c = Saved(Run(War, 151));
        Campaign.SwitchTo(c, Mch);
        c.TitleRun = Run(Mch, 31);
        Assert.Equal(JobSwitch.Resume, Campaign.SwitchFor(c, War));
        Campaign.SwitchTo(c, War);

        var next = Campaign.Next(c)!;
        Assert.Equal((0, 151, false), (next.Slot, next.StartFloor, next.ResetFirst));
        Assert.Equal((Mch, 31, 1), (c.ParkedRun.JobId, c.ParkedRun.NextFloor, c.FarmSlot));
    }

    [Fact]
    public void ARunStartedByHandGoesOnFromItsSetInItsSlot()
    {
        var c = new Configuration { TitleRun = new TitleRunState { Attempts = 4, BestFloor = 160 } };
        Assert.True(Campaign.TakeOver(c, Mch, 67, 1, default));
        var next = Campaign.Next(c)!;
        Assert.Equal((1, 61, false), (next.Slot, next.StartFloor, next.ResetFirst));
        Assert.Equal((Mch, 5, 160, 0), (c.TitleRun.JobId, c.TitleRun.Attempts, c.TitleRun.BestFloor, c.FarmSlot));
    }

    [Fact]
    public void ARunStartedByHandNeverTakesTheSlotOfOneOfOurs()
    {
        var going = Saved(Run(War, 151));
        Assert.False(Campaign.TakeOver(going, Mch, 61, 1, default));
        Assert.Equal((War, 151), (going.TitleRun.JobId, going.TitleRun.NextFloor));
        var parked = Saved(new TitleRunState(), Run(War, 151));
        Assert.False(Campaign.TakeOver(parked, Mch, 61, 1, default));
        Assert.True(Campaign.TakeOver(parked, Mch, 61, 0, default));
        Assert.True(parked.ParkedRun.Active);
    }

    [Fact]
    public void ARunStartedByHandIsLookedForWhereOursWasnt()
    {
        var lost = Saved(new TitleRunState { Attempts = 12, BestFloor = 175 });
        Assert.Equal(lost.FarmSlot, Campaign.OwnRunSlot(lost));
        var never = Saved(new TitleRunState());
        Assert.Equal(never.TitleSlot, Campaign.OwnRunSlot(never));
        var parked = Saved(new TitleRunState { Attempts = 3 }, Run(War, 151));
        Assert.Equal(parked.TitleSlot, Campaign.OwnRunSlot(parked));
    }

    [Fact]
    public void ARunThatIsntInTheSlotPickedCanBePickedAgain()
    {
        var c = Saved(new TitleRunState { Attempts = 12, BestFloor = 175 });
        var (wrong, right) = (c.TitleSlot, c.FarmSlot);
        Assert.True(Campaign.TakeOver(c, Mch, 11, wrong, default));
        Assert.True(Campaign.NotThere(c));
        Assert.Equal((false, 12, 175), (c.TitleRun.Active, c.TitleRun.Attempts, c.TitleRun.BestFloor));
        Assert.True(Campaign.TakeOver(c, Mch, 11, right, default));
        Assert.Equal((right, 11), (Campaign.Next(c)!.Slot, Campaign.Next(c)!.StartFloor));
    }

    [Fact]
    public void OnceInsideTheRunIsOnTheFloorWeSee()
    {
        var c = Saved(new TitleRunState());
        Assert.True(Campaign.TakeOver(c, Mch, 11, c.TitleSlot, default));
        Assert.True(Campaign.Seen(c.TitleRun, 1));
        Assert.Equal(1, c.TitleRun.NextFloor);
        Assert.False(Campaign.NotThere(c));
        Assert.True(c.TitleRun.Active);
        var ours = Run(War, 151);
        Assert.False(Campaign.Seen(ours, 1));
        Assert.Equal(151, ours.NextFloor);
    }

    [Fact]
    public void AGoalOf100GoesOnPastItsBoss()
    {
        var c = Saved(Run(War, 101));
        c.Goal = 0;
        Assert.Equal(100, c.GoalFloor);
        Assert.Equal((101, false), (Campaign.Next(c)!.StartFloor, Campaign.Next(c)!.ResetFirst));
        c.TitleRun.NextFloor = 201;
        Assert.Null(Campaign.Next(c));
    }

    [Theory]
    [InlineData(100, 100, 200, false)] // knocked out by its boss
    [InlineData(101, 100, 200, true)]
    [InlineData(150, 200, 200, false)]
    [InlineData(99, 100, 100, false)]
    public void TheTitleOf100ComesWithARunThatEndsPastIt(int floor, int goal, int last, bool earned)
        => Assert.Equal(earned, SetEnd.EarnedByEnding(floor, goal, last));

    [Fact]
    public void AnEmptyArenaIsWaitedLongerOn99()
        => Assert.True(SetEnd.EmptyArena(99) > SetEnd.EmptyArena(90));

    [Theory]
    [InlineData(90, false, true, true)]   // it only appears once the boss is down
    [InlineData(99, false, true, false)]  // there from the start: the fight is still to come
    [InlineData(99, false, false, false)]
    [InlineData(99, true, true, false)]   // out of combat after a Raising
    [InlineData(99, true, false, true)]
    public void TheExitInSightMeansTheBossIsDown(int floor, bool engaged, bool alive, bool down)
        => Assert.Equal(down, SetEnd.ExitMeansDown(floor, engaged, alive));

    [Fact]
    public void ALoadingFloorIsNotLeftInAHurry() => Assert.True(SetEnd.LeaveAfter(true) > 30 && SetEnd.LeaveAfter(false) < 10);

    [Fact]
    public void ALostRunStartsOverInItsOwnSlot()
    {
        var c = Saved(Run(War, 151));
        Campaign.SwitchTo(c, Mch);
        c.TitleRun = new TitleRunState();
        Assert.Equal(JobSwitch.None, Campaign.SwitchFor(c, Mch));
        Assert.Equal(1, Campaign.Next(c)!.Slot);
        Assert.Equal(JobSwitch.Resume, Campaign.SwitchFor(c, War));
    }

    [Theory]
    [InlineData(151, 31)]
    [InlineData(31, 151)]
    public void AThirdJobTakesTheSlotOfTheLowerRun(int title, int parked)
    {
        var c = Saved(Run(War, title), Run(Mch, parked));
        var slot = title < parked ? c.TitleSlot : c.FarmSlot;
        Assert.Equal(JobSwitch.Replace, Campaign.SwitchFor(c, Whm));
        Campaign.SwitchTo(c, Whm);
        Assert.Equal(151, c.ParkedRun.NextFloor);
        Assert.False(c.TitleRun.Active);
        Assert.Equal(slot, c.TitleSlot);
    }

    [Theory]
    [InlineData(War)]
    [InlineData(0u)]
    public void TheSameOrAnUnknownJobChangesNothing(uint job) => Assert.Equal(JobSwitch.None, Campaign.SwitchFor(Saved(Run(War, 151)), job));
}
