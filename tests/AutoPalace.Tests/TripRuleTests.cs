using System;
using System.Linq;
using AutoPalace.Engine;
using Xunit;

namespace AutoPalace.Tests;

public class TripRuleTests
{
    [Theory]
    [InlineData(true, false, 0, 60, TripStep.Arrived)]
    [InlineData(true, true, 90, 900, TripStep.Arrived)]
    [InlineData(false, false, 0, 60, TripStep.Wait)]
    [InlineData(false, false, 10, 60, TripStep.Wait)]
    [InlineData(false, false, 20, 60, TripStep.GiveUp)]
    [InlineData(false, true, 0, 60, TripStep.Wait)]
    [InlineData(false, true, 20, 60, TripStep.EnterRoom)]
    [InlineData(false, true, 61, 120, TripStep.GiveUp)]
    [InlineData(false, false, 0, 601, TripStep.GiveUp)]
    public void WhatComesNext(bool inside, bool atKeeper, int idle, int since, TripStep expected)
        => Assert.Equal(expected, TripRule.Next(inside, atKeeper, TimeSpan.FromSeconds(idle), TimeSpan.FromSeconds(since)));

    [Fact]
    public void TheRoomIsTheLineNamedAfterItOrTheFirst()
    {
        Assert.Equal(1, TripRule.RoomLine(["Talk", "Enter the Andron", "Cancel"], "Enter the Andron"));
        Assert.Equal(0, TripRule.RoomLine(["Retire to an inn room.", "Nothing."], ""));
        Assert.Equal(0, TripRule.RoomLine(["Something else"], "Enter the Andron"));
    }

    [Fact]
    public void EveryInnIsItsOwn()
    {
        Assert.Equal(8, TripRule.Inns.Select(i => i.Keeper).Distinct().Count());
        Assert.Equal(8, TripRule.Inns.Select(i => i.Room).Distinct().Count());
    }
}
