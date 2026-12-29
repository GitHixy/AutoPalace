using AutoPalace.Learning;
using Xunit;

namespace AutoPalace.Tests;

public class SetClockTests
{
    private static readonly TimeSpan Usual = TimeSpan.FromMinutes(5.4);

    private static FloorRecord Boss(double seconds, string job = "WAR", bool timedOut = false, bool died = false)
        => new() { Floor = 30, Job = job, Seconds = seconds, TimedOut = timedOut, Died = died };

    [Fact]
    public void The_longest_of_the_last_three_wins_counts()
    {
        Assert.Equal(674, SetClock.BossSeconds([Boss(900), Boss(674), Boss(431), Boss(600)], "WAR", 30, true));
        Assert.Equal(0, SetClock.BossSeconds([Boss(700, "BRD"), Boss(700, timedOut: true), Boss(700, died: true)], "WAR", 30, true));
        Assert.Equal(0, SetClock.BossSeconds([Boss(700)], "WAR", 40, true));
    }

    [Fact]
    public void A_slow_first_floor_can_still_leave_minutes_to_spare()
    {
        // 5:05 on the first of ten: past a floor's budget, seven minutes to spare at the usual 269 s a floor and 602 s a boss.
        Assert.Equal(422, SetClock.ToSpare(TimeSpan.FromSeconds(305), 8, 268.9, 602.2).TotalSeconds, 0);
        Assert.True(SetClock.ToSpare(TimeSpan.FromMinutes(50), 1, 268.9, 602.2) < TimeSpan.Zero);
    }

    [Fact]
    public void A_fight_won_with_a_Strength_takes_longer_without_one()
    {
        var helped = Boss(446);
        helped.Pomanders = ["Strength"];
        Assert.Equal(446, SetClock.BossSeconds([helped], "WAR", 30, true));
        Assert.Equal(580, SetClock.BossSeconds([helped], "WAR", 30, false), 0);
        Assert.Equal(559, SetClock.BossSeconds([Boss(559)], "WAR", 30, false));
    }

    [Fact]
    public void A_long_boss_leaves_less_for_each_floor()
    {
        Assert.Equal(Usual, SetClock.PerFloor(Usual, 0));
        Assert.Equal(Usual, SetClock.PerFloor(Usual, 300));
        Assert.InRange(SetClock.PerFloor(Usual, 674).TotalMinutes, 5.0, 5.1);
        Assert.Equal(3.5, SetClock.PerFloor(Usual, 3000).TotalMinutes, 3);
    }

    [Fact]
    public void NotLateFromTheFirstSecondWhereTheUsualPaceFillsTheHour()
    {
        // Pilgrim's Traverse 81-90: 302 s a floor and 733 for the boss.
        Assert.False(SetClock.Late(TimeSpan.FromSeconds(30), 0, 302, 733));
        Assert.True(SetClock.Late(TimeSpan.FromSeconds(320), 0, 302, 733));
        Assert.False(SetClock.Late(TimeSpan.FromSeconds(1500), 4, 302, 733));
        Assert.True(SetClock.Late(TimeSpan.FromSeconds(1600), 4, 302, 733));
        // With time to spare in the set, only what's left counts.
        Assert.False(SetClock.Late(TimeSpan.FromSeconds(700), 0, 170, 300));
        Assert.True(SetClock.Late(TimeSpan.FromSeconds(1800), 0, 170, 300));
    }
}
